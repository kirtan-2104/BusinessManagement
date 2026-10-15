using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using Xunit;

namespace BusinessManagement.UnitTests.Restaurant;

public class OrderKotAndSplitBillTests
{
    [Fact]
    public void RestaurantOrder_AddItemsAndTotals_ShouldCalculateAccurately()
    {
        var tenantId = Guid.NewGuid();
        var order = new RestaurantOrder(
            Guid.NewGuid(),
            tenantId,
            "RO-202610-0001",
            OrderType.DineIn,
            Guid.NewGuid(),
            "T-05",
            2,
            Guid.NewGuid(),
            "Alice Server"
        );

        // 2 Pizzas @ $15 each with 10% tax
        order.AddItem(Guid.NewGuid(), "Pizza", 2, 15.00m, 10.0m, PreparationStation.HotKitchen);
        // 2 Cocktails @ $10 each with 5% tax
        order.AddItem(Guid.NewGuid(), "Cocktail", 2, 10.00m, 5.0m, PreparationStation.Bar);

        // SubTotal: 30 + 20 = 50.00
        Assert.Equal(50.00m, order.SubTotal);
        // Tax: (30 * 0.10) + (20 * 0.05) = 3.00 + 1.00 = 4.00
        Assert.Equal(4.00m, order.TaxTotal);

        // Recalculate with 10% discount, 5% service charge, $5 tip
        order.RecalculateTotals(
            discountPercent: 10m,
            serviceChargePercent: 5m,
            tipAmount: 5m
        );

        // DiscountAmount = 50 * 0.10 = 5.00
        Assert.Equal(5.00m, order.DiscountAmount);
        // ServiceChargeAmount = (50 - 5) * 0.05 = 2.25
        Assert.Equal(2.25m, order.ServiceChargeAmount);
        // Tip = 5.00
        Assert.Equal(5.00m, order.TipAmount);
        // GrandTotal = 50 (subtotal) + 4 (tax) - 5 (discount) + 2.25 (service charge) + 5 (tip) = 56.25
        Assert.Equal(56.25m, order.GrandTotal);
    }

    [Fact]
    public void RestaurantOrder_FireKot_ShouldCreateStationSeparatedKots()
    {
        var tenantId = Guid.NewGuid();
        var order = new RestaurantOrder(
            Guid.NewGuid(),
            tenantId,
            "RO-202610-0002",
            OrderType.DineIn,
            Guid.NewGuid(),
            "T-02",
            2,
            Guid.NewGuid(),
            "Bob Server"
        );

        order.AddItem(Guid.NewGuid(), "Steak", 1, 30.00m, 0, PreparationStation.HotKitchen, "Medium Rare");
        order.AddItem(Guid.NewGuid(), "Caesar Salad", 1, 12.00m, 0, PreparationStation.ColdPantry);
        order.AddItem(Guid.NewGuid(), "Mojito", 2, 8.00m, 0, PreparationStation.Bar);

        int seq = 100;
        var newKots = order.FireUnfiredItemsToKots(station => $"KOT-{++seq}");

        Assert.Equal(3, newKots.Count);
        Assert.Equal(RestaurantOrderStatus.KitchenSent, order.Status);
        Assert.All(order.Items, i => Assert.True(i.IsFiredToKitchen));

        var hotKot = newKots.FirstOrDefault(k => k.Station == PreparationStation.HotKitchen);
        Assert.NotNull(hotKot);
        Assert.Single(hotKot.Items);
        Assert.Equal("Steak", hotKot.Items.First().ItemName);

        var barKot = newKots.FirstOrDefault(k => k.Station == PreparationStation.Bar);
        Assert.NotNull(barKot);
        Assert.Single(barKot.Items);
        Assert.Equal("Mojito", barKot.Items.First().ItemName);

        // Advance bar KOT
        barKot.StartPreparation();
        Assert.Equal(KotStatus.InPreparation, barKot.Status);
        barKot.MarkReady();
        Assert.Equal(KotStatus.Ready, barKot.Status);
        barKot.MarkServed();
        Assert.Equal(KotStatus.Served, barKot.Status);
    }

    [Fact]
    public void RestaurantOrder_SplitBillEqually_ShouldDistributeSharesAccurately()
    {
        var tenantId = Guid.NewGuid();
        var order = new RestaurantOrder(
            Guid.NewGuid(),
            tenantId,
            "RO-202610-0003",
            OrderType.DineIn,
            Guid.NewGuid(),
            "T-03",
            4,
            Guid.NewGuid(),
            "Carol Server"
        );

        order.AddItem(Guid.NewGuid(), "Combo Platter", 4, 25.00m, 10m, PreparationStation.HotKitchen);
        // SubTotal: 100, Tax: 10, Total: 110
        order.RecalculateTotals();

        var guestCount = 4;
        var subTotalPerPerson = Math.Round(order.SubTotal / guestCount, 2);
        var taxPerPerson = Math.Round(order.TaxTotal / guestCount, 2);
        var totalPerPerson = subTotalPerPerson + taxPerPerson;

        Assert.Equal(25.00m, subTotalPerPerson);
        Assert.Equal(2.50m, taxPerPerson);
        Assert.Equal(27.50m, totalPerPerson);
        Assert.Equal(order.GrandTotal, totalPerPerson * guestCount);
    }
}
