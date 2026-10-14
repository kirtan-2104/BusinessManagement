using BusinessManagement.Modules.Manufacturing.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Manufacturing;

public class ProductionOrderLifecycleTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _bomId = Guid.NewGuid();
    private readonly Guid _finishedGoodId = Guid.NewGuid();
    private readonly Guid _rawWhId = Guid.NewGuid();
    private readonly Guid _finWhId = Guid.NewGuid();

    [Fact]
    public void ProductionOrder_StateTransitions_ShouldFollowStrictLifecycle()
    {
        var order = new ProductionOrder(
            Guid.NewGuid(),
            _tenantId,
            "PRD-20261015-001",
            _bomId,
            _finishedGoodId,
            "FG-001",
            "Finished Product",
            plannedQuantity: 100m,
            unitCode: "PCS",
            sourceRawWarehouseId: _rawWhId,
            targetFinishedWarehouseId: _finWhId,
            scheduledStartDate: DateTime.UtcNow,
            scheduledEndDate: DateTime.UtcNow.AddDays(3));

        order.Status.Should().Be(ProductionOrderStatus.Draft);

        order.Plan();
        order.Status.Should().Be(ProductionOrderStatus.Planned);

        order.Release();
        order.Status.Should().Be(ProductionOrderStatus.Released);

        order.StartProduction();
        order.Status.Should().Be(ProductionOrderStatus.InProduction);
        order.ActualStartDate.Should().NotBeNull();

        // Record partial output: 60 completed
        order.RecordOutput(completedQty: 60m, scrappedQty: 2m);
        order.CompletedQuantity.Should().Be(60m);
        order.ScrappedQuantity.Should().Be(2m);
        order.Status.Should().Be(ProductionOrderStatus.InProduction);

        // Record final output: 40 completed -> Total = 100 -> Completed!
        order.RecordOutput(completedQty: 40m, scrappedQty: 1m);
        order.CompletedQuantity.Should().Be(100m);
        order.ScrappedQuantity.Should().Be(3m);
        order.Status.Should().Be(ProductionOrderStatus.Completed);
        order.ActualEndDate.Should().NotBeNull();
    }

    [Fact]
    public void ProductionOrder_StartProductionBeforeRelease_ShouldThrow()
    {
        var order = new ProductionOrder(
            Guid.NewGuid(),
            _tenantId,
            "PRD-002",
            _bomId,
            _finishedGoodId,
            "FG-001",
            "Finished Product",
            plannedQuantity: 50m,
            unitCode: "PCS",
            sourceRawWarehouseId: _rawWhId,
            targetFinishedWarehouseId: _finWhId,
            scheduledStartDate: DateTime.UtcNow,
            scheduledEndDate: DateTime.UtcNow.AddDays(2));

        var act = () => order.StartProduction();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Must be Released first*");
    }

    [Fact]
    public void ProductionOrder_CancelCompletedOrder_ShouldThrow()
    {
        var order = new ProductionOrder(
            Guid.NewGuid(),
            _tenantId,
            "PRD-003",
            _bomId,
            _finishedGoodId,
            "FG-001",
            "Finished Product",
            plannedQuantity: 10m,
            unitCode: "PCS",
            sourceRawWarehouseId: _rawWhId,
            targetFinishedWarehouseId: _finWhId,
            scheduledStartDate: DateTime.UtcNow,
            scheduledEndDate: DateTime.UtcNow.AddDays(1));

        order.Release();
        order.StartProduction();
        order.RecordOutput(10m);

        var act = () => order.Cancel("Try cancelling completed");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Cannot cancel a completed production order*");
    }
}
