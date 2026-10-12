using BusinessManagement.Modules.Purchase.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Purchase;

public class GoodsReceiptNoteTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _supplierId = Guid.NewGuid();

    [Fact]
    public void GoodsReceiptNote_DualUnitReceipt_HoldsBothBagsAndWeight()
    {
        var grn = new GoodsReceiptNote(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            warehouseId: _warehouseId,
            supplierId: _supplierId,
            grnNumber: "GRN-202610-0001",
            receivedDate: DateTime.UtcNow
        );

        var productId = Guid.NewGuid();
        grn.AddItem(
            productId: productId,
            receivedQty: 1250m, // 1,250 KG
            unitCode: "KG",
            receivedBags: 50m, // 50 Bags @ 25 KG
            batchNumber: "LOT-PP-2026-01",
            remarks: "Standard 25kg bags intact"
        );

        grn.Items.Should().HaveCount(1);
        var item = grn.Items.First();
        item.ReceivedQty.Should().Be(1250m);
        item.ReceivedBags.Should().Be(50m);
        item.BatchNumber.Should().Be("LOT-PP-2026-01");
        grn.Status.Should().Be(GoodsReceiptStatus.Draft);
    }

    [Fact]
    public void GoodsReceiptNote_Post_BecomesImmutable()
    {
        var grn = new GoodsReceiptNote(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            warehouseId: _warehouseId,
            supplierId: _supplierId,
            grnNumber: "GRN-202610-0002",
            receivedDate: DateTime.UtcNow
        );

        grn.AddItem(Guid.NewGuid(), 100m, "KG");
        grn.Inspect("QC_INSPECTOR", "All passed");
        grn.Status.Should().Be(GoodsReceiptStatus.Inspected);

        grn.Post("WAREHOUSE_MGR");
        grn.Status.Should().Be(GoodsReceiptStatus.Posted);
        grn.PostedAt.Should().NotBeNull();
        grn.PostedBy.Should().Be("WAREHOUSE_MGR");

        // Attempting to modify or add items to posted GRN must throw
        var actAdd = () => grn.AddItem(Guid.NewGuid(), 50m, "KG");
        actAdd.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot add items to a posted goods receipt*");

        // Attempting to silently cancel posted GRN must throw
        var actCancel = () => grn.Cancel();
        actCancel.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot cancel a posted goods receipt*");
    }
}
