using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;

namespace BusinessManagement.Modules.Services.Services;

public interface IServiceBillingService
{
    Task<List<ServiceContractDto>> GetContractsAsync(Guid? clientId = null, bool? activeOnly = null, CancellationToken cancellationToken = default);
    Task<ServiceContractDto> CreateContractAsync(CreateServiceContractRequest request, CancellationToken cancellationToken = default);

    Task<List<ProjectExpenseClaimDto>> GetExpenseClaimsAsync(Guid? projectId = null, ExpenseClaimStatus? status = null, CancellationToken cancellationToken = default);
    Task<ProjectExpenseClaimDto> LogExpenseClaimAsync(CreateExpenseClaimRequest request, CancellationToken cancellationToken = default);
    Task<ProjectExpenseClaimDto> SubmitExpenseClaimAsync(Guid claimId, CancellationToken cancellationToken = default);
    Task<ProjectExpenseClaimDto> ApproveExpenseClaimAsync(Guid claimId, CancellationToken cancellationToken = default);
    Task<ProjectExpenseClaimDto> RejectExpenseClaimAsync(Guid claimId, string reason, CancellationToken cancellationToken = default);

    Task<ServiceInvoiceResultDto> GenerateInvoiceAsync(Guid projectId, GenerateServiceInvoiceRequest request, CancellationToken cancellationToken = default);
}
