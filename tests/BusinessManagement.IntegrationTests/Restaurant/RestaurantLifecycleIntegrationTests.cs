using BusinessManagement.IntegrationTests.Database;
using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using BusinessManagement.Modules.Restaurant.Persistence;
using BusinessManagement.Modules.Restaurant.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Restaurant;

public class RestaurantLifecycleIntegrationTests
{
    private static (
        RestaurantDbContext restaurantDb,
        TableService tableService,
        MenuService menuService,
        RestaurantOrderService orderService,
        Guid tenantId
    ) CreateTestEnvironment(string dbName)
    {
        var tenantId = Guid.NewGuid();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<RestaurantDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var restaurantDb = new RestaurantDbContext(options, tenantContext, userContext);

        var tableService = new TableService(restaurantDb, tenantContext);
        var menuService = new MenuService(restaurantDb, tenantContext);
        var orderService = new RestaurantOrderService(restaurantDb, tenantContext, userContext);

        return (restaurantDb, tableService, menuService, orderService, tenantId);
    }

    [Fact]
    public async Task FullRestaurantDiningLifecycle_SeatsTable_AddsItems_FiresKot_ServesTicket_SplitsBill_SettlesOrder_AndCleansTable()
    {
        var dbName = $"RestaurantTestDb_{Guid.NewGuid()}";
        var (restaurantDb, tableService, menuService, orderService, tenantId) =
            CreateTestEnvironment(dbName);

        // 1. Create Dining Table on Floor Plan
        var table = await tableService.CreateTableAsync(new CreateTableRequest(
            SectionName: "Main Dining",
            TableNumber: "T-10",
            SeatingCapacity: 4,
            PositionX: 120,
            PositionY: 200,
            Notes: "Window view"
        ));

        table.Status.Should().Be(TableStatus.Available);
        table.TableNumber.Should().Be("T-10");

        // 2. Create Menu Items with Recipe Ingredients & Food Costing
        var steakItem = await menuService.CreateMenuItemAsync(new CreateMenuItemRequest(
            ItemCode: "STEAK-RIBEYE",
            Name: "Prime Ribeye Steak",
            Category: "Main Courses",
            SellingPrice: 35.00m,
            TaxRatePercent: 10m,
            PreparationStation: PreparationStation.HotKitchen,
            PreparationTimeMinutes: 18,
            AllergenInfo: "Contains Butter/Dairy",
            Description: "12oz USDA Prime Ribeye with herb butter",
            Recipes: new List<CreateMenuItemRecipeRequest>
            {
                new(Guid.NewGuid(), "Raw Ribeye Cut", 1, "Pc", 10.00m),
                new(Guid.NewGuid(), "Garlic Herb Butter", 0.05m, "Kg", 20.00m) // 1.00
            }
        ));

        steakItem.CalculatedFoodCost.Should().Be(11.00m);
        // Food cost %: (11.00 / 35.00) * 100 = 31.43%
        steakItem.FoodCostPercentage.Should().BeApproximately(31.43m, 0.1m);

        var beerItem = await menuService.CreateMenuItemAsync(new CreateMenuItemRequest(
            ItemCode: "BEER-IPA",
            Name: "Hazy IPA Pint",
            Category: "Beverages",
            SellingPrice: 8.00m,
            TaxRatePercent: 5m,
            PreparationStation: PreparationStation.Bar,
            PreparationTimeMinutes: 2
        ));

        var dessertItem = await menuService.CreateMenuItemAsync(new CreateMenuItemRequest(
            ItemCode: "DES-TIRAMISU",
            Name: "Classic Tiramisu",
            Category: "Desserts",
            SellingPrice: 10.00m,
            TaxRatePercent: 10m,
            PreparationStation: PreparationStation.DessertStation,
            PreparationTimeMinutes: 5
        ));

        // 3. Customer Seating & Dine-In Order Creation
        var order = await orderService.CreateOrderAsync(new CreateRestaurantOrderRequest(
            OrderType: OrderType.DineIn,
            TableId: table.Id,
            GuestCount: 2,
            CustomerName: "John Doe",
            Notes: "Anniversary dinner"
        ));

        order.Status.Should().Be(RestaurantOrderStatus.Open);
        order.TableNumber.Should().Be("T-10");

        // Verify table is now occupied
        var updatedTable = await tableService.GetTableByIdAsync(table.Id);
        updatedTable.Status.Should().Be(TableStatus.Occupied);
        updatedTable.CurrentOrderId.Should().Be(order.Id);

        // 4. Add Items to Order
        await orderService.AddItemToOrderAsync(order.Id, new AddOrderItemRequest(steakItem.Id, Quantity: 2, SpecialInstructions: "1 Medium, 1 Medium Rare"));
        await orderService.AddItemToOrderAsync(order.Id, new AddOrderItemRequest(beerItem.Id, Quantity: 2));
        var orderWithItems = await orderService.AddItemToOrderAsync(order.Id, new AddOrderItemRequest(dessertItem.Id, Quantity: 1));

        orderWithItems.Items.Should().HaveCount(3);
        // SubTotal: (2 * 35) + (2 * 8) + (1 * 10) = 70 + 16 + 10 = 96.00
        orderWithItems.SubTotal.Should().Be(96.00m);
        // Tax: (70 * 0.10) + (16 * 0.05) + (10 * 0.10) = 7.00 + 0.80 + 1.00 = 8.80
        orderWithItems.TaxTotal.Should().Be(8.80m);

        // 5. Fire KOTs to Kitchen
        var kots = await orderService.FireKotAsync(order.Id);
        kots.Should().HaveCount(3); // 1 HotKitchen, 1 Bar, 1 DessertStation

        // 6. Kitchen Display System (KDS) Verification
        var hotTickets = await orderService.GetKdsTicketsAsync(PreparationStation.HotKitchen);
        hotTickets.Should().ContainSingle();
        var steakKot = hotTickets.First();
        steakKot.TableNumber.Should().Be("T-10");
        steakKot.Items.First().ItemName.Should().Be("Prime Ribeye Steak");

        // Kitchen staff advances status
        var inPrepKot = await orderService.UpdateKotStatusAsync(steakKot.Id, KotStatus.InPreparation);
        inPrepKot.Status.Should().Be(KotStatus.InPreparation);
        inPrepKot.PreparationStartedAt.Should().NotBeNull();

        var readyKot = await orderService.UpdateKotStatusAsync(steakKot.Id, KotStatus.Ready);
        readyKot.Status.Should().Be(KotStatus.Ready);

        var servedKot = await orderService.UpdateKotStatusAsync(steakKot.Id, KotStatus.Served);
        servedKot.Status.Should().Be(KotStatus.Served);

        // 7. Split Bill Calculation (Equal 2 Guests)
        var splitResult = await orderService.SplitBillAsync(order.Id, new SplitBillRequest(
            SplitType: SplitType.SplitEqually,
            SplitEvenGuestCount: 2
        ));

        splitResult.Shares.Should().HaveCount(2);
        splitResult.Shares[0].SubTotal.Should().Be(48.00m);
        splitResult.Shares[0].TaxAmount.Should().Be(4.40m);
        splitResult.Shares[0].TotalAmount.Should().Be(52.40m);

        // 8. Order Settlement & Payment
        var settledOrder = await orderService.SettleOrderAsync(order.Id, new SettleOrderRequest(
            PaymentMethod: "CreditCard",
            ServiceChargePercent: 5m,
            TipAmount: 10m
        ));

        settledOrder.Status.Should().Be(RestaurantOrderStatus.Paid);
        settledOrder.SalesInvoiceId.Should().NotBeNull();
        settledOrder.ClosedAt.Should().NotBeNull();

        // 9. Table Maintenance & Cleaning Flow
        var tableAfterSettlement = await tableService.GetTableByIdAsync(table.Id);
        tableAfterSettlement.Status.Should().Be(TableStatus.CleaningRequired);

        var readyTable = await tableService.MarkCleaningDoneAsync(table.Id);
        readyTable.Status.Should().Be(TableStatus.Available);
        readyTable.CurrentOrderId.Should().BeNull();
    }
}
