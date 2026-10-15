using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using BusinessManagement.Modules.Restaurant.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class RestaurantController : ApiController
{
    private readonly ITableService _tableService;
    private readonly IMenuService _menuService;
    private readonly IRestaurantOrderService _orderService;

    public RestaurantController(
        ITableService tableService,
        IMenuService menuService,
        IRestaurantOrderService orderService)
    {
        _tableService = tableService;
        _menuService = menuService;
        _orderService = orderService;
    }

    // --- Tables ---
    [HttpGet("tables")]
    public async Task<ActionResult<ApiResponse<List<DiningTableDto>>>> GetTables(
        [FromQuery] string? section,
        [FromQuery] TableStatus? status,
        CancellationToken ct)
    {
        var tables = await _tableService.GetTablesAsync(section, status, ct);
        return OkResponse(tables);
    }

    [HttpGet("tables/{id}")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> GetTable(Guid id, CancellationToken ct)
    {
        var table = await _tableService.GetTableByIdAsync(id, ct);
        return OkResponse(table);
    }

    [HttpPost("tables")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> CreateTable(
        [FromBody] CreateTableRequest request,
        CancellationToken ct)
    {
        var table = await _tableService.CreateTableAsync(request, ct);
        return OkResponse(table);
    }

    [HttpPut("tables/{id}")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> UpdateTable(
        Guid id,
        [FromBody] UpdateTableRequest request,
        CancellationToken ct)
    {
        var table = await _tableService.UpdateTableAsync(id, request, ct);
        return OkResponse(table);
    }

    [HttpPut("tables/{id}/position")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> UpdateTablePosition(
        Guid id,
        [FromBody] UpdateTablePositionRequest request,
        CancellationToken ct)
    {
        var table = await _tableService.UpdateTablePositionAsync(id, request.PositionX, request.PositionY, ct);
        return OkResponse(table);
    }

    [HttpPost("tables/{id}/occupy")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> OccupyTable(
        Guid id,
        [FromQuery] Guid orderId,
        CancellationToken ct)
    {
        var table = await _tableService.OccupyTableAsync(id, orderId, ct);
        return OkResponse(table);
    }

    [HttpPost("tables/{id}/transfer")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> TransferTable(
        Guid id,
        [FromQuery] Guid targetTableId,
        CancellationToken ct)
    {
        var table = await _tableService.TransferTableAsync(id, targetTableId, ct);
        return OkResponse(table);
    }

    [HttpPost("tables/{id}/vacate")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> VacateTable(Guid id, CancellationToken ct)
    {
        var table = await _tableService.VacateTableAsync(id, ct);
        return OkResponse(table);
    }

    [HttpPost("tables/{id}/cleaned")]
    public async Task<ActionResult<ApiResponse<DiningTableDto>>> MarkCleaningDone(Guid id, CancellationToken ct)
    {
        var table = await _tableService.MarkCleaningDoneAsync(id, ct);
        return OkResponse(table);
    }

    // --- Menu & Recipes ---
    [HttpGet("menu")]
    public async Task<ActionResult<ApiResponse<List<MenuItemDto>>>> GetMenu(
        [FromQuery] string? category,
        [FromQuery] bool activeOnly,
        CancellationToken ct)
    {
        var menu = await _menuService.GetMenuItemsAsync(category, activeOnly, ct);
        return OkResponse(menu);
    }

    [HttpGet("menu/{id}")]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> GetMenuItem(Guid id, CancellationToken ct)
    {
        var item = await _menuService.GetMenuItemByIdAsync(id, ct);
        return OkResponse(item);
    }

    [HttpPost("menu")]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> CreateMenuItem(
        [FromBody] CreateMenuItemRequest request,
        CancellationToken ct)
    {
        var item = await _menuService.CreateMenuItemAsync(request, ct);
        return OkResponse(item);
    }

    [HttpPut("menu/{id}")]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> UpdateMenuItem(
        Guid id,
        [FromBody] UpdateMenuItemRequest request,
        CancellationToken ct)
    {
        var item = await _menuService.UpdateMenuItemAsync(id, request, ct);
        return OkResponse(item);
    }

    [HttpPost("menu/{id}/recipe")]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> AddOrUpdateRecipe(
        Guid id,
        [FromBody] CreateMenuItemRecipeRequest request,
        CancellationToken ct)
    {
        var item = await _menuService.AddOrUpdateRecipeAsync(id, request, ct);
        return OkResponse(item);
    }

    [HttpDelete("menu/{id}/recipe/{recipeId}")]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> RemoveRecipe(
        Guid id,
        Guid recipeId,
        CancellationToken ct)
    {
        var item = await _menuService.RemoveRecipeAsync(id, recipeId, ct);
        return OkResponse(item);
    }

    [HttpPost("menu/{id}/toggle-availability")]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> ToggleAvailability(Guid id, CancellationToken ct)
    {
        var item = await _menuService.ToggleAvailabilityAsync(id, ct);
        return OkResponse(item);
    }

    // --- Orders ---
    [HttpGet("orders")]
    public async Task<ActionResult<ApiResponse<List<RestaurantOrderDto>>>> GetOrders(
        [FromQuery] RestaurantOrderStatus? status,
        [FromQuery] Guid? tableId,
        CancellationToken ct)
    {
        var orders = await _orderService.GetOrdersAsync(status, tableId, ct);
        return OkResponse(orders);
    }

    [HttpGet("orders/{id}")]
    public async Task<ActionResult<ApiResponse<RestaurantOrderDto>>> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await _orderService.GetOrderByIdAsync(id, ct);
        return OkResponse(order);
    }

    [HttpPost("orders")]
    public async Task<ActionResult<ApiResponse<RestaurantOrderDto>>> CreateOrder(
        [FromBody] CreateRestaurantOrderRequest request,
        CancellationToken ct)
    {
        var order = await _orderService.CreateOrderAsync(request, ct);
        return OkResponse(order);
    }

    [HttpPost("orders/{id}/items")]
    public async Task<ActionResult<ApiResponse<RestaurantOrderDto>>> AddItem(
        Guid id,
        [FromBody] AddOrderItemRequest request,
        CancellationToken ct)
    {
        var order = await _orderService.AddItemToOrderAsync(id, request, ct);
        return OkResponse(order);
    }

    [HttpPut("orders/{id}/items/{itemId}")]
    public async Task<ActionResult<ApiResponse<RestaurantOrderDto>>> UpdateItemQuantity(
        Guid id,
        Guid itemId,
        [FromBody] UpdateOrderItemQuantityRequest request,
        CancellationToken ct)
    {
        var order = await _orderService.UpdateItemQuantityAsync(id, itemId, request.Quantity, ct);
        return OkResponse(order);
    }

    [HttpDelete("orders/{id}/items/{itemId}")]
    public async Task<ActionResult<ApiResponse<RestaurantOrderDto>>> RemoveItem(
        Guid id,
        Guid itemId,
        CancellationToken ct)
    {
        var order = await _orderService.RemoveItemAsync(id, itemId, ct);
        return OkResponse(order);
    }

    [HttpPost("orders/{id}/fire-kot")]
    public async Task<ActionResult<ApiResponse<List<KitchenOrderTicketDto>>>> FireKot(Guid id, CancellationToken ct)
    {
        var kots = await _orderService.FireKotAsync(id, ct);
        return OkResponse(kots);
    }

    [HttpPost("orders/{id}/settle")]
    public async Task<ActionResult<ApiResponse<RestaurantOrderDto>>> SettleOrder(
        Guid id,
        [FromBody] SettleOrderRequest request,
        CancellationToken ct)
    {
        var order = await _orderService.SettleOrderAsync(id, request, ct);
        return OkResponse(order);
    }

    [HttpPost("orders/{id}/split-bill")]
    public async Task<ActionResult<ApiResponse<SplitBillResultDto>>> SplitBill(
        Guid id,
        [FromBody] SplitBillRequest request,
        CancellationToken ct)
    {
        var result = await _orderService.SplitBillAsync(id, request, ct);
        return OkResponse(result);
    }

    // --- Kitchen Display System (KDS) ---
    [HttpGet("kds")]
    public async Task<ActionResult<ApiResponse<List<KitchenOrderTicketDto>>>> GetKdsTickets(
        [FromQuery] PreparationStation? station,
        [FromQuery] KotStatus? status,
        CancellationToken ct)
    {
        var tickets = await _orderService.GetKdsTicketsAsync(station, status, ct);
        return OkResponse(tickets);
    }

    [HttpPost("kds/tickets/{kotId}/status")]
    public async Task<ActionResult<ApiResponse<KitchenOrderTicketDto>>> UpdateKotStatus(
        Guid kotId,
        [FromQuery] KotStatus status,
        CancellationToken ct)
    {
        var ticket = await _orderService.UpdateKotStatusAsync(kotId, status, ct);
        return OkResponse(ticket);
    }
}
