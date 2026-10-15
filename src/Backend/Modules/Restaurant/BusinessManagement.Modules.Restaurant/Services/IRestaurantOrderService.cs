using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;

namespace BusinessManagement.Modules.Restaurant.Services;

public interface IRestaurantOrderService
{
    Task<List<RestaurantOrderDto>> GetOrdersAsync(RestaurantOrderStatus? status = null, Guid? tableId = null, CancellationToken cancellationToken = default);
    Task<RestaurantOrderDto> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RestaurantOrderDto> CreateOrderAsync(CreateRestaurantOrderRequest request, CancellationToken cancellationToken = default);
    Task<RestaurantOrderDto> AddItemToOrderAsync(Guid orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default);
    Task<RestaurantOrderDto> UpdateItemQuantityAsync(Guid orderId, Guid itemId, int quantity, CancellationToken cancellationToken = default);
    Task<RestaurantOrderDto> RemoveItemAsync(Guid orderId, Guid itemId, CancellationToken cancellationToken = default);
    Task<List<KitchenOrderTicketDto>> FireKotAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<List<KitchenOrderTicketDto>> GetKdsTicketsAsync(PreparationStation? station = null, KotStatus? status = null, CancellationToken cancellationToken = default);
    Task<KitchenOrderTicketDto> UpdateKotStatusAsync(Guid kotId, KotStatus newStatus, CancellationToken cancellationToken = default);
    Task<RestaurantOrderDto> SettleOrderAsync(Guid orderId, SettleOrderRequest request, CancellationToken cancellationToken = default);
    Task<SplitBillResultDto> SplitBillAsync(Guid orderId, SplitBillRequest request, CancellationToken cancellationToken = default);
}
