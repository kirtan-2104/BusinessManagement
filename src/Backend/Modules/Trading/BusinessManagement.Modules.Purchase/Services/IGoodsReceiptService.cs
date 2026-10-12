using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Purchase.Services;

public interface IGoodsReceiptService
{
    Task<GoodsReceiptDto> CreateReceiptAsync(CreateGoodsReceiptDto dto, CancellationToken ct = default);
    Task<GoodsReceiptDto> InspectReceiptAsync(Guid id, InspectGoodsReceiptDto dto, CancellationToken ct = default);
    Task<GoodsReceiptDto> PostReceiptAsync(Guid id, CancellationToken ct = default);
    Task<GoodsReceiptDto> CancelReceiptAsync(Guid id, CancellationToken ct = default);
    Task<GoodsReceiptDto> GetReceiptByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<GoodsReceiptDto>> GetReceiptsAsync(Guid? supplierId, Guid? warehouseId, GoodsReceiptStatus? status, int page, int pageSize, CancellationToken ct = default);
}
