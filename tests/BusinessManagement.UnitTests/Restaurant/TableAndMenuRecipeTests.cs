using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Restaurant;

public class TableAndMenuRecipeTests
{
    [Fact]
    public void DiningTable_LifecycleTransitions_ShouldWorkCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var table = new DiningTable(Guid.NewGuid(), tenantId, "Main Floor", "T-01", 4, 10, 20);

        Assert.Equal(TableStatus.Available, table.Status);
        Assert.Null(table.CurrentOrderId);

        var orderId = Guid.NewGuid();
        table.Occupy(orderId);
        Assert.Equal(TableStatus.Occupied, table.Status);
        Assert.Equal(orderId, table.CurrentOrderId);

        table.RequestBill();
        Assert.Equal(TableStatus.BillRequested, table.Status);

        table.MarkNeedsCleaning();
        Assert.Equal(TableStatus.CleaningRequired, table.Status);
        Assert.Null(table.CurrentOrderId);

        table.Vacate();
        Assert.Equal(TableStatus.Available, table.Status);
    }

    [Fact]
    public void MenuItem_FoodCostCalculation_ShouldCalculateCostAndMarginCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var item = new MenuItem(
            Guid.NewGuid(),
            tenantId,
            "PIZZA-MARG",
            "Margherita Pizza",
            "Pizza",
            sellingPrice: 15.00m,
            taxRatePercent: 10m,
            preparationStation: PreparationStation.HotKitchen,
            preparationTimeMinutes: 12
        );

        // Add Ingredients: Flour ($0.50), Cheese ($2.00), Tomato Sauce ($1.00)
        item.AddOrUpdateRecipe(Guid.NewGuid(), "Flour", 0.25m, "Kg", 2.00m); // 0.25 * 2.00 = 0.50
        item.AddOrUpdateRecipe(Guid.NewGuid(), "Mozzarella Cheese", 0.15m, "Kg", 13.3333m); // 0.15 * 13.3333 ~ 2.00
        item.AddOrUpdateRecipe(Guid.NewGuid(), "Tomato Sauce", 0.10m, "Kg", 10.00m); // 0.10 * 10 = 1.00

        item.RecalculateFoodCost();

        // Total Cost: ~3.50
        Assert.True(item.CalculatedFoodCost >= 3.49m && item.CalculatedFoodCost <= 3.51m);

        // Food Cost Percentage: (3.50 / 15.00) * 100 = ~23.33%
        Assert.True(item.FoodCostPercentage >= 23.0m && item.FoodCostPercentage <= 24.0m);
    }

    [Fact]
    public void MenuItem_RemoveRecipe_ShouldRecalculateFoodCost()
    {
        var tenantId = Guid.NewGuid();
        var item = new MenuItem(
            Guid.NewGuid(),
            tenantId,
            "BURGER-CLASSIC",
            "Classic Burger",
            "Burgers",
            sellingPrice: 10.00m
        );

        var bunRecipe = item.AddOrUpdateRecipe(Guid.NewGuid(), "Burger Bun", 1, "Pc", 1.00m);
        var pattyRecipe = item.AddOrUpdateRecipe(Guid.NewGuid(), "Beef Patty", 1, "Pc", 3.00m);

        Assert.Equal(4.00m, item.CalculatedFoodCost);
        Assert.Equal(40.00m, item.FoodCostPercentage);

        item.RemoveRecipe(bunRecipe.Id);

        Assert.Equal(3.00m, item.CalculatedFoodCost);
        Assert.Equal(30.00m, item.FoodCostPercentage);
    }
}
