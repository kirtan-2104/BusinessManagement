using BusinessManagement.Finance.Core.Entities;

namespace BusinessManagement.Finance.Core.DTOs;

public record LedgerTransactionLineDto(
    DateTime Date,
    string EntryNumber,
    Guid JournalEntryId,
    JournalSourceType SourceType,
    string? SourceDocumentNumber,
    string Narration,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance);

public record AccountLedgerStatementDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountClassification Classification,
    AccountCategory Category,
    string Currency,
    DateTime FromDate,
    DateTime ToDate,
    decimal OpeningBalance,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal ClosingBalance,
    IReadOnlyList<LedgerTransactionLineDto> Transactions);

public record TrialBalanceItemDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountClassification Classification,
    AccountCategory Category,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal NetDebit,
    decimal NetCredit);

public record TrialBalanceReportDto(
    DateTime AsOfDate,
    decimal TotalDebit,
    decimal TotalCredit,
    bool IsBalanced,
    decimal Difference,
    IReadOnlyList<TrialBalanceItemDto> Accounts);
