using BusinessManagement.Modules.Payment.DTOs;

namespace BusinessManagement.Modules.Payment.Services;

public interface ICustomerReceiptService
{
    Task<CustomerReceiptDto> CreateCustomerReceiptAsync(CreateCustomerReceiptDto dto, CancellationToken ct = default);
    Task<CustomerReceiptDto> ReverseReceiptAsync(Guid id, string reason, CancellationToken ct = default);
    Task<CustomerReceiptDto> GetReceiptByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<CustomerReceiptDto>> GetReceiptsAsync(Guid? customerId = null, CancellationToken ct = default);
}
