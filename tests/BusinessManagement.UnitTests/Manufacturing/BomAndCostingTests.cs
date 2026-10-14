using BusinessManagement.Modules.Manufacturing.Entities;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Manufacturing;

public class BomAndCostingTests
{
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _finishedGoodId = Guid.NewGuid();

    [Fact]
    public void BillOfMaterials_AddItem_CalculatesEffectiveQuantityAndLineCostWithScrap()
    {
        var bom = new BillOfMaterials(
            Guid.NewGuid(),
            _tenantId,
            _finishedGoodId,
            "FG-CAKE-1KG",
            "Chocolate Cake 1kg",
            "BOM-CAKE-V1",
            "Standard Recipe",
            outputQuantity: 10m, // Produces 10 cakes per batch
            unitCode: "PCS",
            laborCostPerBatch: 500m,
            overheadCostPerBatch: 200m);

        // Ingredient 1: Flour 5 KG per batch with 10% scrap @ 40/KG -> 5.5 KG * 40 = 220
        var item1 = bom.AddItem(
            Guid.NewGuid(),
            "RM-FLOUR",
            "Wheat Flour",
            quantityPerBatch: 5m,
            unitCode: "KG",
            scrapPercent: 10m,
            estimatedUnitCost: 40m);

        // Ingredient 2: Cocoa Powder 2 KG per batch with 0% scrap @ 150/KG -> 2 KG * 150 = 300
        var item2 = bom.AddItem(
            Guid.NewGuid(),
            "RM-COCOA",
            "Cocoa Powder",
            quantityPerBatch: 2m,
            unitCode: "KG",
            scrapPercent: 0m,
            estimatedUnitCost: 150m);

        item1.EffectiveQuantityPerBatch.Should().Be(5.5m);
        item1.LineCost.Should().Be(220m);

        item2.EffectiveQuantityPerBatch.Should().Be(2m);
        item2.LineCost.Should().Be(300m);

        // Total Material Cost = 220 + 300 = 520
        // Total Batch Cost = 520 + 500 labor + 200 overhead = 1220
        bom.CalculateTotalBatchCost().Should().Be(1220m);

        // Unit Cost = 1220 / 10 cakes = 122 per cake
        bom.CalculateUnitCost().Should().Be(122m);
    }

    [Fact]
    public void BillOfMaterials_Activate_FailsWhenNoItems()
    {
        var bom = new BillOfMaterials(
            Guid.NewGuid(),
            _tenantId,
            _finishedGoodId,
            "FG-001",
            "Product 1",
            "BOM-001",
            "Empty BOM",
            outputQuantity: 1m,
            unitCode: "PCS");

        var act = () => bom.Activate();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*no raw material components*");
    }

    [Fact]
    public void BillOfMaterials_Deprecate_UpdatesStatusToObsolete()
    {
        var bom = new BillOfMaterials(
            Guid.NewGuid(),
            _tenantId,
            _finishedGoodId,
            "FG-001",
            "Product 1",
            "BOM-001",
            "Active BOM",
            outputQuantity: 1m,
            unitCode: "PCS");

        bom.AddItem(Guid.NewGuid(), "RM-01", "Raw Material 1", 1m, "KG");
        bom.Activate();
        bom.Status.Should().Be(BomStatus.Active);

        bom.Deprecate();
        bom.Status.Should().Be(BomStatus.Obsolete);
    }
}
