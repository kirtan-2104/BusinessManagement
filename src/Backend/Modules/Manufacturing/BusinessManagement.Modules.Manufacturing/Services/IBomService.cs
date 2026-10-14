using BusinessManagement.Modules.Manufacturing.DTOs;

namespace BusinessManagement.Modules.Manufacturing.Services;

public interface IBomService
{
    Task<List<BomDto>> GetBomsAsync(Guid? finishedGoodProductId = null, CancellationToken cancellationToken = default);
    Task<BomDto?> GetBomByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BomDto> CreateBomAsync(CreateBomRequest request, CancellationToken cancellationToken = default);
    Task<BomDto> ActivateBomAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BomDto> DeprecateBomAsync(Guid id, CancellationToken cancellationToken = default);
}
