using BusinessManagement.Modules.Purchase.DTOs;
using BusinessManagement.Modules.Purchase.Entities;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Purchase.Services;

public interface IPurchaseBillService
{
    Task<PurchaseBillDto> CreateBillAsync(CreatePurchaseBillDto dto, CancellationToken ct = default);
    Task<PurchaseBillDto> PostBillAsync(Guid id, CancellationToken ct = default);
    Task<PurchaseBillDto> CancelBillAsync(Guid id, CancellationToken ct = default);
    Task<PurchaseBillDto> GetBillByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<PurchaseBillDto>> GetBillsAsync(Guid? supplierId, PurchaseBillStatus? status, int page, int pageSize, CancellationToken ct = default);
}
