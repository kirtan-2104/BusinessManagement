using BusinessManagement.Modules.Payment.DTOs;

namespace BusinessManagement.Modules.Payment.Services;

public interface IReceivablesService
{
    Task<ReceivablesSummaryDto> GetReceivablesSummaryAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CustomerAgingDto>> GetCustomerAgingAsync(DateTime? asOfDate = null, CancellationToken ct = default);
    Task<CustomerStatementDto> GetCustomerStatementAsync(Guid customerId, DateTime fromDate, DateTime toDate, CancellationToken ct = default);
}
