using System.Diagnostics;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Tax;
using BusinessManagement.Modules.Inventory.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.IntegrationTests;

public class PerformanceProfilingIntegrationTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _productId = Guid.NewGuid();

    [Fact]
    public void HighThroughput_JournalPosting_MustCompleteWithinTimeBudget()
    {
        const int iterations = 500;
        var sw = Stopwatch.StartNew();

        var debitAcc = Guid.NewGuid();
        var creditAcc = Guid.NewGuid();

        for (int i = 0; i < iterations; i++)
        {
            var jv = new JournalEntry(
                id: Guid.NewGuid(),
                tenantId: _tenantId,
                branchId: _branchId,
                entryNumber: $"JV-PERF-{i:D5}",
                date: DateTime.UtcNow,
                narration: $"Performance stress transaction {i}");

            jv.AddLine(debitAcc, debit: 250.75m, credit: 0m);
            jv.AddLine(creditAcc, debit: 0m, credit: 250.75m);
            jv.Post($"JV-PERF-{i:D5}", "perf-runner");

            jv.Status.Should().Be(JournalEntryStatus.Posted);
        }

        sw.Stop();
        // 500 double-entry postings must complete comfortably under 1000ms
        sw.ElapsedMilliseconds.Should().BeLessThan(1000, "In-memory financial posting should be sub-millisecond per transaction.");
    }

    [Fact]
    public void HighThroughput_StockMovement_CalculatesRunningBalanceEfficiently()
    {
        const int iterations = 1000;
        var movements = new List<StockMovement>(iterations);
        var now = DateTime.UtcNow;

        var sw = Stopwatch.StartNew();

        decimal runningQty = 0m;
        for (int i = 0; i < iterations; i++)
        {
            var qty = (i % 2 == 0) ? 10m : -5m;
            runningQty += qty;

            var movement = new StockMovement(
                id: Guid.NewGuid(),
                tenantId: _tenantId,
                warehouseId: _warehouseId,
                productId: _productId,
                movementType: (qty > 0) ? MovementType.PurchaseReceipt : MovementType.SalesIssue,
                quantity: qty,
                unitCode: "PCS",
                referenceType: "Benchmark",
                referenceId: Guid.NewGuid(),
                referenceNumber: $"BM-{i}",
                movementDate: now.AddMinutes(i),
                unitCost: 100m);

            movements.Add(movement);
        }

        var totalQty = movements.Sum(m => m.Quantity);
        sw.Stop();

        totalQty.Should().Be(runningQty);
        sw.ElapsedMilliseconds.Should().BeLessThan(500, "1000 stock movements ledger calculation should take less than 500ms.");
    }

    [Fact]
    public void HighThroughput_TaxCalculation_MustBeHighlyPerformant()
    {
        const int iterations = 2000;
        var calculator = new GstTaxCalculator();

        var sw = Stopwatch.StartNew();

        for (int i = 0; i < iterations; i++)
        {
            bool isInterstate = (i % 2 == 0);
            string partyState = isInterstate ? "27" : "29";
            string branchState = "29";

            var result = calculator.CalculateTax(
                taxableAmount: 1500.50m,
                gstRatePercent: 18m,
                partyStateCode: partyState,
                branchStateCode: branchState);

            if (isInterstate)
            {
                result.TotalTaxAmount.Should().Be(270.09m);
                result.IsInterstate.Should().BeTrue();
                result.IgstAmount.Should().Be(270.09m);
                result.CgstAmount.Should().Be(0m);
            }
            else
            {
                result.TotalTaxAmount.Should().Be(270.08m);
                result.IsInterstate.Should().BeFalse();
                result.CgstAmount.Should().Be(135.04m);
                result.SgstAmount.Should().Be(135.04m);
            }
        }

        sw.Stop();
        sw.ElapsedMilliseconds.Should().BeLessThan(300, "2000 multi-state tax computations should execute in under 300ms.");
    }
}
