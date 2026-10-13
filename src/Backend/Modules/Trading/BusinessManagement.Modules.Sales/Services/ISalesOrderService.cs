using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;

namespace BusinessManagement.Modules.Sales.Services;

public interface ISalesOrderService
{
    Task<SalesOrderDto> CreateOrderAsync(CreateSalesOrderDto dto, CancellationToken ct = default);
    Task<SalesOrderDto> ConfirmOrderAsync(Guid id, CancellationToken ct = default);
    Task<SalesOrderDto> CancelOrderAsync(Guid id, string reason, CancellationToken ct = default);
    Task<SalesOrderDto> GetOrderByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<SalesOrderDto>> GetOrdersAsync(Guid? customerId = null, SalesOrderStatus? status = null, CancellationToken ct = default);
    Task<CustomerCreditStatusDto> GetCustomerCreditStatusAsync(Guid customerId, CancellationToken ct = default);
}
