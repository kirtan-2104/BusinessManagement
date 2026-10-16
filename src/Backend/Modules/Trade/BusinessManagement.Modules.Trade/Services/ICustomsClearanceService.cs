using BusinessManagement.Modules.Trade.DTOs;

namespace BusinessManagement.Modules.Trade.Services;

public interface ICustomsClearanceService
{
    Task<List<CustomsDeclarationDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomsDeclarationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomsDeclarationDto> CreateAsync(CreateCustomsDeclarationRequest request, CancellationToken cancellationToken = default);
    Task<CustomsDeclarationDto> PayDutyAsync(Guid id, PayDutyRequest request, CancellationToken cancellationToken = default);
    Task<CustomsDeclarationDto> GrantClearanceAsync(Guid id, GrantCustomsClearanceRequest request, CancellationToken cancellationToken = default);
}
