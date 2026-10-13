using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.Payment.Services;

public interface IPaymentService
{
    Task<SupplierPaymentDto> CreateSupplierPaymentAsync(CreateSupplierPaymentDto dto, CancellationToken ct = default);
    Task<SupplierPaymentDto> GetPaymentByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<SupplierPaymentDto>> GetPaymentsAsync(Guid? supplierId, int page, int pageSize, CancellationToken ct = default);
    Task<SupplierPaymentDto> ReverseSupplierPaymentAsync(Guid id, string reason, CancellationToken ct = default);
}
