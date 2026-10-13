using BusinessManagement.Finance.Tax;
using BusinessManagement.Modules.Sales.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Sales;

public class SalesInvoiceUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly ITaxCalculator _taxCalculator = new GstTaxCalculator();

    [Fact]
    public void SalesInvoice_IntraStateGst_SplitsIntoCgstAndSgst()
    {
        // Branch in Maharashtra ("27"), Customer in Maharashtra ("27") -> Intra-state
        var taxableAmount = 100000m;
        var gstRate = 18m;
        var taxResult = _taxCalculator.CalculateTax(taxableAmount, gstRate, "27", "27");

        taxResult.IsInterstate.Should().BeFalse();
        taxResult.CgstRate.Should().Be(9m);
        taxResult.CgstAmount.Should().Be(9000m);
        taxResult.SgstRate.Should().Be(9m);
        taxResult.SgstAmount.Should().Be(9000m);
        taxResult.IgstAmount.Should().Be(0m);
        taxResult.TotalTaxAmount.Should().Be(18000m);

        var invoice = new SalesInvoice(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            invoiceNumber: "INV-202610-0001",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30),
            placeOfSupplyStateCode: "27",
            isInterState: false
        );

        invoice.AddItem(
            productId: Guid.NewGuid(),
            quantity: 1000m,
            unitCode: "KG",
            unitPrice: 100m,
            discountPercent: 0m,
            taxPercent: 18m,
            hsnCode: "390110",
            taxableAmount: taxableAmount,
            cgstRate: taxResult.CgstRate,
            cgstAmount: taxResult.CgstAmount,
            sgstRate: taxResult.SgstRate,
            sgstAmount: taxResult.SgstAmount,
            igstRate: taxResult.IgstRate,
            igstAmount: taxResult.IgstAmount,
            lineTotal: taxableAmount + taxResult.TotalTaxAmount
        );

        invoice.SubTotal.Should().Be(100000m);
        invoice.CgstAmount.Should().Be(9000m);
        invoice.SgstAmount.Should().Be(9000m);
        invoice.IgstAmount.Should().Be(0m);
        invoice.TotalTaxAmount.Should().Be(18000m);
        invoice.TotalAmount.Should().Be(118000m);
        invoice.OutstandingBalance.Should().Be(118000m);
    }

    [Fact]
    public void SalesInvoice_InterStateGst_CalculatesFullIgst()
    {
        // Branch in Maharashtra ("27"), Customer in Gujarat ("24") -> Inter-state
        var taxableAmount = 200000m;
        var gstRate = 18m;
        var taxResult = _taxCalculator.CalculateTax(taxableAmount, gstRate, "24", "27");

        taxResult.IsInterstate.Should().BeTrue();
        taxResult.CgstAmount.Should().Be(0m);
        taxResult.SgstAmount.Should().Be(0m);
        taxResult.IgstRate.Should().Be(18m);
        taxResult.IgstAmount.Should().Be(36000m);
        taxResult.TotalTaxAmount.Should().Be(36000m);

        var invoice = new SalesInvoice(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            invoiceNumber: "INV-202610-0002",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30),
            placeOfSupplyStateCode: "24",
            isInterState: true
        );

        invoice.AddItem(
            productId: Guid.NewGuid(),
            quantity: 2000m,
            unitCode: "KG",
            unitPrice: 100m,
            discountPercent: 0m,
            taxPercent: 18m,
            hsnCode: "390110",
            taxableAmount: taxableAmount,
            cgstRate: 0m,
            cgstAmount: 0m,
            sgstRate: 0m,
            sgstAmount: 0m,
            igstRate: taxResult.IgstRate,
            igstAmount: taxResult.IgstAmount,
            lineTotal: taxableAmount + taxResult.TotalTaxAmount
        );

        invoice.CgstAmount.Should().Be(0m);
        invoice.SgstAmount.Should().Be(0m);
        invoice.IgstAmount.Should().Be(36000m);
        invoice.TotalAmount.Should().Be(236000m);
    }

    [Fact]
    public void SalesInvoice_Post_EnforcesImmutability()
    {
        var invoice = new SalesInvoice(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            invoiceNumber: "INV-202610-0003",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30),
            placeOfSupplyStateCode: "27",
            isInterState: false
        );

        invoice.AddItem(Guid.NewGuid(), 10m, "KG", 100m, 0m, 18m, null, 1000m, 9m, 90m, 9m, 90m, 0m, 0m, 1180m);
        invoice.Post("TEST_ADMIN");

        invoice.Status.Should().Be(SalesInvoiceStatus.Posted);
        invoice.PostedBy.Should().Be("TEST_ADMIN");

        // Attempting to add an item to posted invoice must throw
        var act = () => invoice.AddItem(Guid.NewGuid(), 5m, "KG", 100m, 0m, 18m, null, 500m, 9m, 45m, 9m, 45m, 0m, 0m, 590m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*non-draft*");
    }

    [Fact]
    public void SalesInvoice_PaymentAllocationAndReversal_UpdatesBalanceCorrectly()
    {
        var invoice = new SalesInvoice(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            invoiceNumber: "INV-202610-0004",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow.AddDays(30),
            placeOfSupplyStateCode: "27",
            isInterState: false
        );

        invoice.AddItem(Guid.NewGuid(), 100m, "KG", 100m, 0m, 18m, null, 10000m, 9m, 900m, 9m, 900m, 0m, 0m, 11800m);
        invoice.Post("TEST_ADMIN");

        // Partial payment: 5000
        invoice.RecordPayment(5000m);
        invoice.PaidAmount.Should().Be(5000m);
        invoice.OutstandingBalance.Should().Be(6800m);
        invoice.Status.Should().Be(SalesInvoiceStatus.PartiallyPaid);

        // Final payment: 6800
        invoice.RecordPayment(6800m);
        invoice.PaidAmount.Should().Be(11800m);
        invoice.OutstandingBalance.Should().Be(0m);
        invoice.Status.Should().Be(SalesInvoiceStatus.Paid);

        // Payment reversal: 6800 reversed
        invoice.ReversePayment(6800m);
        invoice.PaidAmount.Should().Be(5000m);
        invoice.OutstandingBalance.Should().Be(6800m);
        invoice.Status.Should().Be(SalesInvoiceStatus.PartiallyPaid);
    }
}
