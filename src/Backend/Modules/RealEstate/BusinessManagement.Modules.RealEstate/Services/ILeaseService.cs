using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;

namespace BusinessManagement.Modules.RealEstate.Services;

public interface ILeaseService
{
    Task<List<LeaseAgreementDto>> GetLeasesAsync(Guid? propertyId = null, Guid? tenantPartyId = null, LeaseStatus? status = null, CancellationToken cancellationToken = default);
    Task<LeaseAgreementDto> GetLeaseByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaseAgreementDto> CreateLeaseAsync(CreateLeaseRequest request, CancellationToken cancellationToken = default);
    Task<LeaseAgreementDto> TerminateLeaseAsync(Guid id, TerminateLeaseRequest request, CancellationToken cancellationToken = default);
    Task<RentRollGenerationResultDto> GenerateRentRollAsync(GenerateRentRollRequest request, CancellationToken cancellationToken = default);
}
