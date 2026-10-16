using BusinessManagement.Modules.Trade.DTOs;

namespace BusinessManagement.Modules.Trade.Services;

public interface IForexHedgingService
{
    Task<List<ForexContractDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ForexContractDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ForexContractDto> CreateAsync(CreateForexContractRequest request, CancellationToken cancellationToken = default);
    Task<ForexContractDto> RevalueAsync(Guid id, RevalueForexContractRequest request, CancellationToken cancellationToken = default);
    Task<ForexContractDto> SettleAsync(Guid id, SettleForexContractRequest request, CancellationToken cancellationToken = default);
}
