using BusinessManagement.Modules.Inventory.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Inventory;

public class StockMovementAndLedgerTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _destWarehouseId = Guid.NewGuid();
    private readonly Guid _productId = Guid.NewGuid();

    [Fact]
    public void StockMovement_Creation_InitializesImmutableLedgerEntry()
    {
        var movementId = Guid.NewGuid();
        var refId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var movement = new StockMovement(
            id: movementId,
            tenantId: _tenantId,
            warehouseId: _warehouseId,
            productId: _productId,
            movementType: MovementType.PurchaseReceipt,
            quantity: 500m,
            unitCode: "KG",
            referenceType: "GoodsReceipt",
            referenceId: refId,
            referenceNumber: "GRN-202610-0001",
            movementDate: now,
            unitCost: 110.50m,
            secondaryQuantity: 20m,
            secondaryUnitCode: "BAG",
            batchNumber: "LOT-2026-001",
            notes: "Initial receipt from supplier"
        );

        movement.Id.Should().Be(movementId);
        movement.TenantId.Should().Be(_tenantId);
        movement.WarehouseId.Should().Be(_warehouseId);
        movement.ProductId.Should().Be(_productId);
        movement.MovementType.Should().Be(MovementType.PurchaseReceipt);
        movement.Quantity.Should().Be(500m);
        movement.UnitCode.Should().Be("KG");
        movement.SecondaryQuantity.Should().Be(20m);
        movement.SecondaryUnitCode.Should().Be("BAG");
        movement.UnitCost.Should().Be(110.50m);
        movement.BatchNumber.Should().Be("LOT-2026-001");
        movement.ReferenceType.Should().Be("GoodsReceipt");
        movement.ReferenceId.Should().Be(refId);
        movement.ReferenceNumber.Should().Be("GRN-202610-0001");
        movement.MovementDate.Should().Be(now);
    }

    [Fact]
    public void StockBalance_CalculatedFromSequenceOfMovements()
    {
        var now = DateTime.UtcNow;
        var movements = new List<StockMovement>
        {
            // Opening balance: 1000 KG
            new(Guid.NewGuid(), _tenantId, _warehouseId, _productId, MovementType.OpeningBalance, 1000m, "KG", "Opening", Guid.NewGuid(), "OP-01", now),
            // Purchase receipt: +500 KG
            new(Guid.NewGuid(), _tenantId, _warehouseId, _productId, MovementType.PurchaseReceipt, 500m, "KG", "GRN", Guid.NewGuid(), "GRN-01", now),
            // Transfer out: -300 KG
            new(Guid.NewGuid(), _tenantId, _warehouseId, _productId, MovementType.TransferOut, -300m, "KG", "Transfer", Guid.NewGuid(), "TRN-01", now),
            // Adjustment write-off: -50 KG
            new(Guid.NewGuid(), _tenantId, _warehouseId, _productId, MovementType.Adjustment, -50m, "KG", "Adjustment", Guid.NewGuid(), "ADJ-01", now),
            // Return back: +20 KG
            new(Guid.NewGuid(), _tenantId, _warehouseId, _productId, MovementType.Return, 20m, "KG", "Return", Guid.NewGuid(), "RET-01", now)
        };

        var finalBalance = movements.Sum(m => m.Quantity);

        // 1000 + 500 - 300 - 50 + 20 = 1170
        finalBalance.Should().Be(1170m);
    }

    [Fact]
    public void WarehouseTransfer_Creation_ValidatesSameSourceAndDestination()
    {
        var act = () => new WarehouseTransfer(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            transferNumber: "TRN-202610-0001",
            sourceWarehouseId: _warehouseId,
            destinationWarehouseId: _warehouseId, // Same warehouse!
            transferDate: DateTime.UtcNow
        );

        act.Should().Throw<ArgumentException>()
            .WithMessage("*cannot be identical*");
    }

    [Fact]
    public void WarehouseTransfer_AddItem_AddsValidLine()
    {
        var transfer = new WarehouseTransfer(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            transferNumber: "TRN-202610-0001",
            sourceWarehouseId: _warehouseId,
            destinationWarehouseId: _destWarehouseId,
            transferDate: DateTime.UtcNow
        );

        transfer.AddItem(_productId, 200m, "KG", 8m, "BAG", "LOT-99");

        transfer.Items.Should().HaveCount(1);
        var item = transfer.Items.First();
        item.ProductId.Should().Be(_productId);
        item.Quantity.Should().Be(200m);
        item.UnitCode.Should().Be("KG");
        item.SecondaryQuantity.Should().Be(8m);
        item.SecondaryUnitCode.Should().Be("BAG");
        item.BatchNumber.Should().Be("LOT-99");
        transfer.Status.Should().Be(TransferStatus.Completed);
    }

    [Fact]
    public void StockAdjustment_Creation_RequiresMandatoryReasonDetails()
    {
        var act = () => new StockAdjustment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            adjustmentNumber: "ADJ-202610-0001",
            warehouseId: _warehouseId,
            adjustmentDate: DateTime.UtcNow,
            reason: AdjustmentReason.Damage,
            reasonDetails: "" // Empty reason details!
        );

        act.Should().Throw<ArgumentException>()
            .WithMessage("*Reason details are mandatory for stock adjustments.*");
    }

    [Fact]
    public void StockAdjustment_AddItem_SupportsNegativeAndPositiveDelta()
    {
        var adj = new StockAdjustment(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            adjustmentNumber: "ADJ-202610-0001",
            warehouseId: _warehouseId,
            adjustmentDate: DateTime.UtcNow,
            reason: AdjustmentReason.PhysicalCountDiscrepancy,
            reasonDetails: "Annual audit cycle count"
        );

        adj.AddItem(_productId, -15m, "KG", -1m, "BAG", "LOT-1", 120m, "Damaged bags during rain");
        adj.AddItem(Guid.NewGuid(), 25m, "KG", 1m, "BAG", "LOT-2", 115m, "Found uncounted bags");

        adj.Items.Should().HaveCount(2);
        var item1 = adj.Items.ElementAt(0);
        var item2 = adj.Items.ElementAt(1);

        item1.QuantityChange.Should().Be(-15m);
        item2.QuantityChange.Should().Be(25m);
        adj.Status.Should().Be(AdjustmentStatus.Completed);
    }
}
