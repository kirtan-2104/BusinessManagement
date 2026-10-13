using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;

namespace BusinessManagement.Modules.Sales.Services;

public interface ISalesInvoiceService
{
    Task<SalesInvoiceDto> CreateInvoiceAsync(CreateSalesInvoiceDto dto, CancellationToken ct = default);
    Task<SalesInvoiceDto> PostInvoiceAsync(Guid id, CancellationToken ct = default);
    Task<SalesInvoiceDto> CancelInvoiceAsync(Guid id, string reason, CancellationToken ct = default);
    Task<SalesInvoiceDto> GetInvoiceByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<SalesInvoiceDto>> GetInvoicesAsync(Guid? customerId = null, SalesInvoiceStatus? status = null, CancellationToken ct = default);
}
