using BusinessManagement.Modules.Purchase.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Purchase;

public class PurchaseOrderTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _supplierId = Guid.NewGuid();

    [Fact]
    public void PurchaseOrder_AddItem_CalculatesTotalsCorrectly()
    {
        var po = new PurchaseOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            orderNumber: "PO-202610-0001",
            orderDate: DateTime.UtcNow
        );

        // 1000 KG @ 120/KG, 5% discount, 18% tax
        // Gross = 120,000. Discount = 6,000. Taxable = 114,000. Tax = 20,520. LineTotal = 134,520.
        po.AddItem(
            productId: Guid.NewGuid(),
            orderedQty: 1000m,
            unitCode: "KG",
            unitPrice: 120m,
            discountPercent: 5m,
            taxPercent: 18m
        );

        po.SubTotal.Should().Be(114000m);
        po.TotalTaxAmount.Should().Be(20520m);
        po.TotalAmount.Should().Be(134520m);
        po.Status.Should().Be(PurchaseOrderStatus.Draft);
    }

    [Fact]
    public void PurchaseOrder_SubmitAndApprove_FollowsLegalTransitions()
    {
        var po = new PurchaseOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            orderNumber: "PO-202610-0002",
            orderDate: DateTime.UtcNow
        );

        po.AddItem(Guid.NewGuid(), 500m, "KG", 100m);

        po.Submit();
        po.Status.Should().Be(PurchaseOrderStatus.Submitted);

        po.Approve();
        po.Status.Should().Be(PurchaseOrderStatus.Approved);
    }

    [Fact]
    public void PurchaseOrder_RecordReceipt_TransitionsStatus()
    {
        var productId = Guid.NewGuid();
        var po = new PurchaseOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            orderNumber: "PO-202610-0003",
            orderDate: DateTime.UtcNow
        );

        po.AddItem(productId, 1000m, "KG", 100m);
        po.Approve();

        // Partial receipt: 400 KG
        po.RecordItemReceipt(productId, 400m);
        po.Status.Should().Be(PurchaseOrderStatus.PartiallyReceived);

        // Final receipt: 600 KG
        po.RecordItemReceipt(productId, 600m);
        po.Status.Should().Be(PurchaseOrderStatus.Received);
    }

    [Fact]
    public void PurchaseOrder_ModifyAfterApproval_ThrowsInvalidOperationException()
    {
        var po = new PurchaseOrder(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            supplierId: _supplierId,
            orderNumber: "PO-202610-0004",
            orderDate: DateTime.UtcNow
        );

        po.AddItem(Guid.NewGuid(), 100m, "KG", 50m);
        po.Approve();

        var act = () => po.AddItem(Guid.NewGuid(), 50m, "KG", 50m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot modify items on non-draft purchase order*");
    }
}
