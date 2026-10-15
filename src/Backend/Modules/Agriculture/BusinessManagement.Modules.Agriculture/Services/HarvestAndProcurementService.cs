using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Agriculture.Services;

public class HarvestAndProcurementService : IHarvestAndProcurementService
{
    private readonly AgricultureDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public HarvestAndProcurementService(AgricultureDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    // --- Weighbridge Tickets ---
    public async Task<List<WeighbridgeTicketDto>> GetWeighbridgeTicketsAsync(CancellationToken cancellationToken = default)
    {
        var list = await _dbContext.WeighbridgeTickets.AsNoTracking()
            .OrderByDescending(t => t.TicketTime)
            .ToListAsync(cancellationToken);

        return list.Select(MapTicket).ToList();
    }

    public async Task<WeighbridgeTicketDto> GetWeighbridgeTicketByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ticket = await _dbContext.WeighbridgeTickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Weighbridge ticket with ID {id} was not found.");

        return MapTicket(ticket);
    }

    public async Task<WeighbridgeTicketDto> CreateWeighbridgeTicketAsync(CreateWeighbridgeTicketRequest request, CancellationToken cancellationToken = default)
    {
        var count = await _dbContext.WeighbridgeTickets.CountAsync(cancellationToken);
        var ticketNumber = $"WB-{DateTime.UtcNow:yyyyMM}-{(count + 1):D4}";

        var ticket = new WeighbridgeTicket(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            ticketNumber,
            request.VehicleNumber,
            request.DriverName,
            request.GrossWeightKg,
            request.TareWeightKg,
            request.WeighmasterName,
            request.TicketTime,
            request.Remarks
        );

        _dbContext.WeighbridgeTickets.Add(ticket);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapTicket(ticket);
    }

    public async Task<WeighbridgeTicketDto> UpdateTareWeightAsync(Guid id, decimal tareWeightKg, CancellationToken cancellationToken = default)
    {
        var ticket = await _dbContext.WeighbridgeTickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Weighbridge ticket with ID {id} was not found.");

        ticket.UpdateTareWeight(tareWeightKg);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapTicket(ticket);
    }

    // --- Harvest Lots ---
    public async Task<List<HarvestLotDto>> GetHarvestLotsAsync(LotStatus? status = null, Guid? seasonId = null, Guid? commodityId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.HarvestLots.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(l => l.Status == status.Value);
        }
        if (seasonId.HasValue)
        {
            query = query.Where(l => l.CropSeasonId == seasonId.Value);
        }
        if (commodityId.HasValue)
        {
            query = query.Where(l => l.CommodityId == commodityId.Value);
        }

        var list = await query.OrderByDescending(l => l.CreatedAt).ToListAsync(cancellationToken);
        return list.Select(MapLot).ToList();
    }

    public async Task<HarvestLotDto> GetHarvestLotByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lot = await _dbContext.HarvestLots.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Harvest lot with ID {id} was not found.");

        return MapLot(lot);
    }

    public async Task<HarvestLotDto> CreateHarvestLotAsync(CreateHarvestLotRequest request, CancellationToken cancellationToken = default)
    {
        var season = await _dbContext.CropSeasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.CropSeasonId, cancellationToken)
            ?? throw new NotFoundException($"Crop season with ID {request.CropSeasonId} was not found.");

        var commodity = await _dbContext.Commodities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CommodityId, cancellationToken)
            ?? throw new NotFoundException($"Commodity with ID {request.CommodityId} was not found.");

        string? ticketNumber = null;
        if (request.WeighbridgeTicketId.HasValue)
        {
            var ticket = await _dbContext.WeighbridgeTickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.WeighbridgeTicketId.Value, cancellationToken);
            ticketNumber = ticket?.TicketNumber;
        }

        var count = await _dbContext.HarvestLots.CountAsync(cancellationToken);
        var lotNumber = $"LOT-{DateTime.UtcNow:yyyyMM}-{(count + 1):D4}";

        var lot = new HarvestLot(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            lotNumber,
            season.Id,
            season.SeasonName,
            commodity.Id,
            commodity.Name,
            request.FarmerPartyId,
            request.FarmerName,
            request.HarvestDate,
            request.NetWeightKg,
            request.AgreedPricePerKg,
            request.MoisturePercentage,
            request.QualityGrade,
            request.WeighbridgeTicketId,
            ticketNumber,
            request.Notes
        );

        _dbContext.HarvestLots.Add(lot);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapLot(lot);
    }

    public async Task<HarvestLotDto> InspectLotQualityAsync(Guid id, InspectHarvestLotRequest request, CancellationToken cancellationToken = default)
    {
        var lot = await _dbContext.HarvestLots.FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Harvest lot with ID {id} was not found.");

        lot.InspectQuality(request.MoisturePercentage, request.QualityGrade, request.QualityInspectorRemarks);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapLot(lot);
    }

    public async Task<HarvestLotDto> AllocateStorageBinAsync(Guid id, AllocateHarvestLotStorageRequest request, CancellationToken cancellationToken = default)
    {
        var lot = await _dbContext.HarvestLots.FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Harvest lot with ID {id} was not found.");

        var bin = await _dbContext.StorageBins.FirstOrDefaultAsync(b => b.Id == request.StorageBinId, cancellationToken)
            ?? throw new NotFoundException($"Storage bin with ID {request.StorageBinId} was not found.");

        // Allocate weight in MT (NetWeightKg / 1000)
        var weightMT = Math.Round(lot.NetWeightKg / 1000m, 2, MidpointRounding.AwayFromZero);
        bin.Allocate(weightMT);

        lot.AllocateStorage(bin.Id, bin.BinCode);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapLot(lot);
    }

    public async Task<HarvestLotDto> MarkLotProcessedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lot = await _dbContext.HarvestLots.FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Harvest lot with ID {id} was not found.");

        lot.MarkProcessed();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapLot(lot);
    }

    public async Task<HarvestLotDto> MarkLotDispatchedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lot = await _dbContext.HarvestLots.FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Harvest lot with ID {id} was not found.");

        if (lot.StorageBinId.HasValue)
        {
            var bin = await _dbContext.StorageBins.FirstOrDefaultAsync(b => b.Id == lot.StorageBinId.Value, cancellationToken);
            if (bin != null)
            {
                var weightMT = Math.Round(lot.NetWeightKg / 1000m, 2, MidpointRounding.AwayFromZero);
                bin.Deallocate(weightMT);
            }
        }

        lot.MarkDispatched();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapLot(lot);
    }

    private static WeighbridgeTicketDto MapTicket(WeighbridgeTicket t) => new(
        t.Id,
        t.TicketNumber,
        t.VehicleNumber,
        t.DriverName,
        t.GrossWeightKg,
        t.TareWeightKg,
        t.NetWeightKg,
        t.WeighmasterName,
        t.TicketTime,
        t.Remarks
    );

    private static HarvestLotDto MapLot(HarvestLot l) => new(
        l.Id,
        l.LotNumber,
        l.CropSeasonId,
        l.CropSeasonName,
        l.CommodityId,
        l.CommodityName,
        l.FarmerPartyId,
        l.FarmerName,
        l.HarvestDate,
        l.WeighbridgeTicketId,
        l.WeighbridgeTicketNumber,
        l.NetWeightKg,
        l.MoisturePercentage,
        l.QualityGrade,
        l.AgreedPricePerKg,
        l.TotalProcurementAmount,
        l.Status,
        l.StorageBinId,
        l.StorageBinCode,
        l.QualityInspectorRemarks,
        l.Notes
    );
}
