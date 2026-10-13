using BusinessManagement.Modules.Sales.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Sales;

public class SalesOrderUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    [Fact]
    public void SalesOrder_AddItem_CalculatesTotalsWithDualUnitsCorrectly()
    {
        var order = new SalesOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            orderNumber: "SO-202610-0001",
            orderDate: DateTime.UtcNow
        );

        // 1000 KG (40 Bags) @ Rs 150/KG, 10% discount, 18% tax
        // Gross: 150,000. Disc: 15,000. Taxable: 135,000. Tax: 24,300. LineTotal: 159,300.
        order.AddItem(
            productId: Guid.NewGuid(),
            orderedQty: 1000m,
            unitCode: "KG",
            unitPrice: 150m,
            discountPercent: 10m,
            taxPercent: 18m,
            secondaryQty: 40m,
            secondaryUnitCode: "BAG"
        );

        order.SubTotal.Should().Be(135000m);
        order.TotalTaxAmount.Should().Be(24300m);
        order.TotalAmount.Should().Be(159300m);
        order.Status.Should().Be(SalesOrderStatus.Draft);

        var item = order.Items.Single();
        item.SecondaryQty.Should().Be(40m);
        item.SecondaryUnitCode.Should().Be("BAG");
    }

    [Fact]
    public void SalesOrder_Confirm_TransitionsStatus()
    {
        var order = new SalesOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            orderNumber: "SO-202610-0002",
            orderDate: DateTime.UtcNow
        );

        order.AddItem(Guid.NewGuid(), 500m, "KG", 100m);
        order.Confirm();

        order.Status.Should().Be(SalesOrderStatus.Confirmed);
    }

    [Fact]
    public void SalesOrder_ConfirmWithoutItems_ThrowsInvalidOperationException()
    {
        var order = new SalesOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            orderNumber: "SO-202610-0003",
            orderDate: DateTime.UtcNow
        );

        var act = () => order.Confirm();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*without line items*");
    }

    [Fact]
    public void SalesOrder_DeliveryProgressTracking_UpdatesStatus()
    {
        var prodId = Guid.NewGuid();
        var order = new SalesOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            orderNumber: "SO-202610-0004",
            orderDate: DateTime.UtcNow
        );

        order.AddItem(prodId, 1000m, "KG", 100m);
        order.Confirm();

        // Partial dispatch: 400 KG
        order.RecordDelivery(prodId, 400m);
        order.Status.Should().Be(SalesOrderStatus.PartiallyDelivered);
        order.Items.Single().DeliveredQty.Should().Be(400m);

        // Complete remaining dispatch: 600 KG
        order.RecordDelivery(prodId, 600m);
        order.Status.Should().Be(SalesOrderStatus.Delivered);
        order.Items.Single().DeliveredQty.Should().Be(1000m);
    }

    [Fact]
    public void SalesOrder_InvoicedProgressTracking_UpdatesStatus()
    {
        var prodId = Guid.NewGuid();
        var order = new SalesOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            customerId: _customerId,
            orderNumber: "SO-202610-0005",
            orderDate: DateTime.UtcNow
        );

        order.AddItem(prodId, 500m, "KG", 200m);
        order.Confirm();

        order.RecordInvoiced(prodId, 250m);
        order.Status.Should().Be(SalesOrderStatus.PartiallyInvoiced);

        order.RecordInvoiced(prodId, 250m);
        order.Status.Should().Be(SalesOrderStatus.Invoiced);
    }
}
