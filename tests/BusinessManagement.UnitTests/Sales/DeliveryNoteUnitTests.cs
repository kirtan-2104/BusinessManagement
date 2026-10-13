using BusinessManagement.Modules.Sales.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Sales;

public class DeliveryNoteUnitTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    [Fact]
    public void DeliveryNote_Dispatch_TransitionsStatus()
    {
        var dn = new DeliveryNote(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            warehouseId: _warehouseId,
            customerId: _customerId,
            deliveryNumber: "DN-202610-0001",
            deliveryDate: DateTime.UtcNow,
            vehicleNumber: "MH-12-AB-1234",
            transporterName: "VRL Logistics"
        );

        dn.AddItem(Guid.NewGuid(), 500m, "KG", 20m, "BAG", "BATCH-001");
        dn.Dispatch("DISPATCHER_USER");

        dn.Status.Should().Be(DeliveryStatus.Dispatched);
        dn.DispatchedBy.Should().Be("DISPATCHER_USER");
        dn.DispatchedAt.Should().NotBeNull();
    }

    [Fact]
    public void DeliveryNote_CancelAfterDispatch_ThrowsInvalidOperationException()
    {
        var dn = new DeliveryNote(
            id: Guid.NewGuid(),
            tenantId: _tenantId,
            branchId: _branchId,
            warehouseId: _warehouseId,
            customerId: _customerId,
            deliveryNumber: "DN-202610-0002",
            deliveryDate: DateTime.UtcNow
        );

        dn.AddItem(Guid.NewGuid(), 100m, "KG");
        dn.Dispatch("USER");

        var act = () => dn.Cancel();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Dispatched delivery notes cannot be cancelled*");
    }
}
