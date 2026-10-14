using BusinessManagement.Modules.Manufacturing.DTOs;
using BusinessManagement.Modules.Manufacturing.Entities;

namespace BusinessManagement.Modules.Manufacturing.Services;

public interface IProductionOrderService
{
    Task<List<ProductionOrderDto>> GetOrdersAsync(ProductionOrderStatus? status = null, CancellationToken cancellationToken = default);
    Task<ProductionOrderDto?> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductionOrderDto> CreateOrderAsync(CreateProductionOrderRequest request, CancellationToken cancellationToken = default);
    Task<ProductionOrderDto> ReleaseOrderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductionIssueDto> IssueMaterialsAsync(Guid orderId, IssueMaterialsRequest request, CancellationToken cancellationToken = default);
    Task<ProductionReceiptDto> CompleteOrderAsync(Guid orderId, CompleteProductionRequest request, CancellationToken cancellationToken = default);
    Task<ProductionCostSheetDto> GetCostSheetAsync(Guid orderId, CancellationToken cancellationToken = default);
}
