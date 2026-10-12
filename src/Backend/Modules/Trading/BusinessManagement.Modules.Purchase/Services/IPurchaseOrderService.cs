using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Purchase.Services;

public interface IPurchaseOrderService
{
    Task<PurchaseOrderDto> CreateOrderAsync(CreatePurchaseOrderDto dto, CancellationToken ct = default);
    Task<PurchaseOrderDto> UpdateOrderAsync(Guid id, UpdatePurchaseOrderDto dto, CancellationToken ct = default);
    Task<PurchaseOrderDto> SubmitOrderAsync(Guid id, CancellationToken ct = default);
    Task<PurchaseOrderDto> ApproveOrderAsync(Guid id, CancellationToken ct = default);
    Task<PurchaseOrderDto> CancelOrderAsync(Guid id, string reason, CancellationToken ct = default);
    Task<PurchaseOrderDto> GetOrderByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<PurchaseOrderDto>> GetOrdersAsync(Guid? supplierId, PurchaseOrderStatus? status, int page, int pageSize, CancellationToken ct = default);
}
