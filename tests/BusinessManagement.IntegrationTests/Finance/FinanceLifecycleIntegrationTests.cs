using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.Finance.Core.Services;
using BusinessManagement.IntegrationTests.Database;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Finance;

public class FinanceLifecycleIntegrationTests
{
    private static (
        FinanceDbContext db,
        AccountService accountService,
        PeriodService periodService,
        JournalService journalService,
        GeneralLedgerService glService,
        TestTenantContext tenantContext,
        Guid branchId
    ) CreateTestContext(string dbName)
    {
        var tenantContext = new TestTenantContext { TenantId = Guid.NewGuid() };
        var userContext = new TestCurrentUserContext();
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var db = new FinanceDbContext(options, tenantContext, userContext);
        var accountService = new AccountService(db, tenantContext);
        var periodService = new PeriodService(db, tenantContext);
        var journalService = new JournalService(db, tenantContext, userContext, periodService);
        var glService = new GeneralLedgerService(db, accountService);
        var branchId = Guid.NewGuid();

        return (db, accountService, periodService, journalService, glService, tenantContext, branchId);
    }

    [Fact]
    public async Task SeedStandardAccounts_PopulatesFullHierarchicalCoA()
    {
        // Arrange
        var (_, accountService, _, _, _, _, _) = CreateTestContext(nameof(SeedStandardAccounts_PopulatesFullHierarchicalCoA));

        // Act
        var accounts = await accountService.GetAccountsAsync();

        // Assert
        accounts.Count.Should().BeGreaterThanOrEqualTo(25);
        accounts.Should().Contain(a => a.Code == "1000" && a.IsSystemAccount && a.Classification == AccountClassification.Asset);
        accounts.Should().Contain(a => a.Code == "1200" && a.IsReconciliationAccount);
        accounts.Should().Contain(a => a.Code == "2000" && a.IsReconciliationAccount);
        accounts.Should().Contain(a => a.Code == "3000" && a.Classification == AccountClassification.Equity);
        accounts.Should().Contain(a => a.Code == "4000" && a.Classification == AccountClassification.Revenue);
        accounts.Should().Contain(a => a.Code == "5000" && a.Classification == AccountClassification.Expense);
    }

    [Fact]
    public async Task FiscalYearAndPeriodLifecycle_Creates12MonthlyPeriods_AndSupportsClosing()
    {
        // Arrange
        var (_, _, periodService, _, _, _, _) = CreateTestContext(nameof(FiscalYearAndPeriodLifecycle_Creates12MonthlyPeriods_AndSupportsClosing));

        // Act - Create FY 2026-27 (April 1, 2026 to March 31, 2027)
        var fy = await periodService.CreateFiscalYearAsync(new CreateFiscalYearDto(
            "FY 2026-27",
            new DateTime(2026, 4, 1),
            new DateTime(2027, 3, 31)));

        // Assert
        fy.Periods.Should().HaveCount(12);
        fy.Periods.All(p => p.IsOpen).Should().BeTrue();

        var firstPeriod = fy.Periods.First();
        firstPeriod.Name.Should().Be("Apr 2026");

        // Act - Close Period 1
        var closed = await periodService.ClosePeriodAsync(firstPeriod.Id);
        closed.Should().BeTrue();

        var reloaded = await periodService.GetFiscalYearByIdAsync(fy.Id);
        reloaded!.Periods.First(p => p.Id == firstPeriod.Id).Status.Should().Be(FiscalPeriodStatus.Closed);
    }

    [Fact]
    public async Task PostJournal_IntoClosedPeriod_ThrowsInvalidOperationException_BR_FIN_03()
    {
        // Arrange
        var (_, accountService, periodService, journalService, _, _, branchId) =
            CreateTestContext(nameof(PostJournal_IntoClosedPeriod_ThrowsInvalidOperationException_BR_FIN_03));

        await accountService.SeedStandardAccountsIfEmptyAsync();
        var cashAcc = (await accountService.GetAccountByCodeAsync("1000"))!;
        var salesAcc = (await accountService.GetAccountByCodeAsync("4000"))!;

        var fy = await periodService.CreateFiscalYearAsync(new CreateFiscalYearDto(
            "FY 2026-27",
            new DateTime(2026, 4, 1),
            new DateTime(2027, 3, 31)));

        // Close April 2026 period
        var aprPeriod = fy.Periods.First(p => p.PeriodNumber == 1);
        await periodService.ClosePeriodAsync(aprPeriod.Id);

        var journalDto = new CreateJournalEntryDto(
            branchId,
            new DateTime(2026, 4, 15),
            "Sale during closed period",
            new List<CreateJournalEntryLineDto>
            {
                new(cashAcc.Id, 1000m, 0m),
                new(salesAcc.Id, 0m, 1000m)
            });

        // Act & Assert (BR-FIN-03)
        var act = async () => await journalService.CreateAndPostJournalAsync(journalDto);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Posting blocked*CLOSED*BR-FIN-03*");
    }

    [Fact]
    public async Task PostBalancedJournal_InOpenPeriod_Succeeds_AndEnforcesEquality_BR_FIN_01()
    {
        // Arrange
        var (_, accountService, periodService, journalService, _, _, branchId) =
            CreateTestContext(nameof(PostBalancedJournal_InOpenPeriod_Succeeds_AndEnforcesEquality_BR_FIN_01));

        await accountService.SeedStandardAccountsIfEmptyAsync();
        var cashAcc = (await accountService.GetAccountByCodeAsync("1000"))!;
        var salesAcc = (await accountService.GetAccountByCodeAsync("4000"))!;

        await periodService.CreateFiscalYearAsync(new CreateFiscalYearDto(
            "FY 2026-27",
            new DateTime(2026, 4, 1),
            new DateTime(2027, 3, 31)));

        var validDto = new CreateJournalEntryDto(
            branchId,
            new DateTime(2026, 5, 10),
            "Cash Sale in May",
            new List<CreateJournalEntryLineDto>
            {
                new(cashAcc.Id, 2500m, 0m, "Cash received"),
                new(salesAcc.Id, 0m, 2500m, "Sales revenue recognized")
            });

        // Act
        var posted = await journalService.CreateAndPostJournalAsync(validDto);

        // Assert
        posted.Status.Should().Be(JournalEntryStatus.Posted);
        posted.EntryNumber.Should().StartWith("JE-202605-");
        posted.TotalAmount.Should().Be(2500m);
        posted.Lines.Should().HaveCount(2);

        // Attempting to post unbalanced entry must fail (BR-FIN-01)
        var unbalancedDto = new CreateJournalEntryDto(
            branchId,
            new DateTime(2026, 5, 12),
            "Unbalanced attempt",
            new List<CreateJournalEntryLineDto>
            {
                new(cashAcc.Id, 1000m, 0m),
                new(salesAcc.Id, 0m, 800m)
            });

        var actUnbalanced = async () => await journalService.CreateAndPostJournalAsync(unbalancedDto);
        await actUnbalanced.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*unbalanced*");
    }

    [Fact]
    public async Task ReversePostedJournal_CreatesOffsettingEntry_AndSwapsSides_BR_FIN_02()
    {
        // Arrange
        var (_, accountService, periodService, journalService, _, _, branchId) =
            CreateTestContext(nameof(ReversePostedJournal_CreatesOffsettingEntry_AndSwapsSides_BR_FIN_02));

        await accountService.SeedStandardAccountsIfEmptyAsync();
        var bankAcc = (await accountService.GetAccountByCodeAsync("1100"))!;
        var rentAcc = (await accountService.GetAccountByCodeAsync("6000"))!;

        // Ensure current period is open
        var today = DateTime.UtcNow.Date;
        await periodService.EnsurePeriodOpenAsync(today);

        var originalDto = new CreateJournalEntryDto(
            branchId,
            today,
            "Office Rent Payment",
            new List<CreateJournalEntryLineDto>
            {
                new(rentAcc.Id, 12000m, 0m, "Rent expense"),
                new(bankAcc.Id, 0m, 12000m, "Bank disbursement")
            });

        var original = await journalService.CreateAndPostJournalAsync(originalDto);

        // Act
        var reversal = await journalService.ReverseJournalAsync(
            original.Id,
            new ReverseJournalEntryDto("Check bounced"));

        // Assert
        reversal.Status.Should().Be(JournalEntryStatus.Posted);
        reversal.EntryNumber.Should().StartWith("REV-");
        reversal.TotalAmount.Should().Be(12000m);

        // Verify Original Entry Marked Reversed
        var reloadedOriginal = await journalService.GetJournalByIdAsync(original.Id);
        reloadedOriginal!.Status.Should().Be(JournalEntryStatus.Reversed);
        reloadedOriginal.IsReversed.Should().BeTrue();
        reloadedOriginal.ReversalReason.Should().Be("Check bounced");
        reloadedOriginal.ReversingJournalEntryId.Should().Be(reversal.Id);

        // Verify Offsetting Swap in Reversal Lines
        var revRentLine = reversal.Lines.First(l => l.AccountId == rentAcc.Id);
        revRentLine.Debit.Should().Be(0m);
        revRentLine.Credit.Should().Be(12000m);

        var revBankLine = reversal.Lines.First(l => l.AccountId == bankAcc.Id);
        revBankLine.Debit.Should().Be(12000m);
        revBankLine.Credit.Should().Be(0m);
    }

    [Fact]
    public async Task GeneralLedgerAndTrialBalance_ComputesRunningBalances_AndProvesEquality()
    {
        // Arrange
        var (_, accountService, periodService, journalService, glService, _, branchId) =
            CreateTestContext(nameof(GeneralLedgerAndTrialBalance_ComputesRunningBalances_AndProvesEquality));

        await accountService.SeedStandardAccountsIfEmptyAsync();
        var cashAcc = (await accountService.GetAccountByCodeAsync("1000"))!;
        var equityAcc = (await accountService.GetAccountByCodeAsync("3000"))!;
        var inventoryAcc = (await accountService.GetAccountByCodeAsync("1300"))!;
        var apAcc = (await accountService.GetAccountByCodeAsync("2000"))!;
        var salesAcc = (await accountService.GetAccountByCodeAsync("4000"))!;
        var arAcc = (await accountService.GetAccountByCodeAsync("1200"))!;

        var today = DateTime.UtcNow.Date;
        await periodService.EnsurePeriodOpenAsync(today);

        // Transaction 1: Owner invests 100,000 cash
        await journalService.CreateAndPostJournalAsync(new CreateJournalEntryDto(
            branchId,
            today.AddDays(-10),
            "Owner Capital Investment",
            new List<CreateJournalEntryLineDto>
            {
                new(cashAcc.Id, 100000m, 0m),
                new(equityAcc.Id, 0m, 100000m)
            }));

        // Transaction 2: Purchased inventory on credit 30,000
        await journalService.CreateAndPostJournalAsync(new CreateJournalEntryDto(
            branchId,
            today.AddDays(-5),
            "Credit Inventory Purchase",
            new List<CreateJournalEntryLineDto>
            {
                new(inventoryAcc.Id, 30000m, 0m),
                new(apAcc.Id, 0m, 30000m)
            }));

        // Transaction 3: Credit sale 45,000
        await journalService.CreateAndPostJournalAsync(new CreateJournalEntryDto(
            branchId,
            today.AddDays(-2),
            "Credit Sale to Customer",
            new List<CreateJournalEntryLineDto>
            {
                new(arAcc.Id, 45000m, 0m),
                new(salesAcc.Id, 0m, 45000m)
            }));

        // Act 1: General Ledger for Cash
        var cashStatement = await glService.GetAccountLedgerStatementAsync(
            cashAcc.Id,
            today.AddDays(-30),
            today);

        cashStatement.TotalDebits.Should().Be(100000m);
        cashStatement.TotalCredits.Should().Be(0m);
        cashStatement.ClosingBalance.Should().Be(100000m);
        cashStatement.Transactions.Should().HaveCount(1);

        // Act 2: Trial Balance Report
        var tb = await glService.GetTrialBalanceAsync(today);

        // Assert Trial Balance
        tb.IsBalanced.Should().BeTrue();
        tb.Difference.Should().Be(0m);
        tb.TotalDebit.Should().Be(175000m);  // Cash(100k) + Inventory(30k) + AR(45k) = 175k
        tb.TotalCredit.Should().Be(175000m); // Equity(100k) + AP(30k) + Sales(45k) = 175k
    }
}
