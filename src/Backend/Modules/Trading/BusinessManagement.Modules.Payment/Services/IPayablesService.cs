using BusinessManagement.Modules.Payment.DTOs;

namespace BusinessManagement.Modules.Payment.Services;

public interface IPayablesService
{
    Task<PayablesSummaryDto> GetPayablesSummaryAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SupplierAgingDto>> GetSupplierAgingAsync(DateTime? asOfDate = null, CancellationToken ct = default);
    Task<SupplierStatementDto> GetSupplierStatementAsync(Guid supplierId, DateTime fromDate, DateTime toDate, CancellationToken ct = default);
}
