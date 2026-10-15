using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;

namespace BusinessManagement.Modules.Agriculture.Services;

public interface IHarvestAndProcurementService
{
    // Weighbridge
    Task<List<WeighbridgeTicketDto>> GetWeighbridgeTicketsAsync(CancellationToken cancellationToken = default);
    Task<WeighbridgeTicketDto> GetWeighbridgeTicketByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WeighbridgeTicketDto> CreateWeighbridgeTicketAsync(CreateWeighbridgeTicketRequest request, CancellationToken cancellationToken = default);
    Task<WeighbridgeTicketDto> UpdateTareWeightAsync(Guid id, decimal tareWeightKg, CancellationToken cancellationToken = default);

    // Harvest Lots
    Task<List<HarvestLotDto>> GetHarvestLotsAsync(LotStatus? status = null, Guid? seasonId = null, Guid? commodityId = null, CancellationToken cancellationToken = default);
    Task<HarvestLotDto> GetHarvestLotByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<HarvestLotDto> CreateHarvestLotAsync(CreateHarvestLotRequest request, CancellationToken cancellationToken = default);
    Task<HarvestLotDto> InspectLotQualityAsync(Guid id, InspectHarvestLotRequest request, CancellationToken cancellationToken = default);
    Task<HarvestLotDto> AllocateStorageBinAsync(Guid id, AllocateHarvestLotStorageRequest request, CancellationToken cancellationToken = default);
    Task<HarvestLotDto> MarkLotProcessedAsync(Guid id, CancellationToken cancellationToken = default);
    Task<HarvestLotDto> MarkLotDispatchedAsync(Guid id, CancellationToken cancellationToken = default);
}
