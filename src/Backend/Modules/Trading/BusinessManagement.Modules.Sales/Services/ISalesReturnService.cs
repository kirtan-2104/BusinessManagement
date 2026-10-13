using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;

namespace BusinessManagement.Modules.Sales.Services;

public interface ISalesReturnService
{
    Task<SalesReturnDto> CreateReturnAsync(CreateSalesReturnDto dto, CancellationToken ct = default);
    Task<SalesReturnDto> CompleteReturnAsync(Guid id, CancellationToken ct = default);
    Task<SalesReturnDto> CancelReturnAsync(Guid id, CancellationToken ct = default);
    Task<SalesReturnDto> GetReturnByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<SalesReturnDto>> GetReturnsAsync(Guid? customerId = null, Guid? warehouseId = null, SalesReturnStatus? status = null, CancellationToken ct = default);
}
