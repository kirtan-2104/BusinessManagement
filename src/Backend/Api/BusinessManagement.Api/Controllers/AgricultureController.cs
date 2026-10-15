using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;
using BusinessManagement.Modules.Agriculture.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class AgricultureController : ApiController
{
    private readonly ICommodityAndSeasonService _seasonCommodityService;
    private readonly IHarvestAndProcurementService _harvestService;
    private readonly IStorageAndColdChainService _storageService;

    public AgricultureController(
        ICommodityAndSeasonService seasonCommodityService,
        IHarvestAndProcurementService harvestService,
        IStorageAndColdChainService storageService)
    {
        _seasonCommodityService = seasonCommodityService;
        _harvestService = harvestService;
        _storageService = storageService;
    }

    // --- Crop Seasons ---
    [HttpGet("seasons")]
    public async Task<ActionResult<ApiResponse<List<CropSeasonDto>>>> GetSeasons([FromQuery] bool? activeOnly, CancellationToken ct)
    {
        var seasons = await _seasonCommodityService.GetSeasonsAsync(activeOnly, ct);
        return OkResponse(seasons);
    }

    [HttpGet("seasons/{id}")]
    public async Task<ActionResult<ApiResponse<CropSeasonDto>>> GetSeason(Guid id, CancellationToken ct)
    {
        var season = await _seasonCommodityService.GetSeasonByIdAsync(id, ct);
        return OkResponse(season);
    }

    [HttpPost("seasons")]
    public async Task<ActionResult<ApiResponse<CropSeasonDto>>> CreateSeason([FromBody] CreateCropSeasonRequest request, CancellationToken ct)
    {
        var season = await _seasonCommodityService.CreateSeasonAsync(request, ct);
        return OkResponse(season);
    }

    [HttpPut("seasons/{id}")]
    public async Task<ActionResult<ApiResponse<CropSeasonDto>>> UpdateSeason(Guid id, [FromBody] UpdateCropSeasonRequest request, CancellationToken ct)
    {
        var season = await _seasonCommodityService.UpdateSeasonAsync(id, request, ct);
        return OkResponse(season);
    }

    [HttpPost("seasons/{id}/status")]
    public async Task<ActionResult<ApiResponse<CropSeasonDto>>> SetSeasonActive(Guid id, [FromQuery] bool isActive, CancellationToken ct)
    {
        var season = await _seasonCommodityService.SetSeasonActiveAsync(id, isActive, ct);
        return OkResponse(season);
    }

    // --- Commodities ---
    [HttpGet("commodities")]
    public async Task<ActionResult<ApiResponse<List<CommodityDto>>>> GetCommodities([FromQuery] CommodityCategory? category, CancellationToken ct)
    {
        var commodities = await _seasonCommodityService.GetCommoditiesAsync(category, ct);
        return OkResponse(commodities);
    }

    [HttpGet("commodities/{id}")]
    public async Task<ActionResult<ApiResponse<CommodityDto>>> GetCommodity(Guid id, CancellationToken ct)
    {
        var commodity = await _seasonCommodityService.GetCommodityByIdAsync(id, ct);
        return OkResponse(commodity);
    }

    [HttpPost("commodities")]
    public async Task<ActionResult<ApiResponse<CommodityDto>>> CreateCommodity([FromBody] CreateCommodityRequest request, CancellationToken ct)
    {
        var commodity = await _seasonCommodityService.CreateCommodityAsync(request, ct);
        return OkResponse(commodity);
    }

    [HttpPut("commodities/{id}")]
    public async Task<ActionResult<ApiResponse<CommodityDto>>> UpdateCommodity(Guid id, [FromBody] UpdateCommodityRequest request, CancellationToken ct)
    {
        var commodity = await _seasonCommodityService.UpdateCommodityAsync(id, request, ct);
        return OkResponse(commodity);
    }

    // --- Mandi Market Prices ---
    [HttpGet("mandi-prices")]
    public async Task<ActionResult<ApiResponse<List<MandiMarketPriceDto>>>> GetMandiPrices([FromQuery] Guid? commodityId, [FromQuery] DateTime? date, CancellationToken ct)
    {
        var prices = await _seasonCommodityService.GetMandiPricesAsync(commodityId, date, ct);
        return OkResponse(prices);
    }

    [HttpPost("mandi-prices")]
    public async Task<ActionResult<ApiResponse<MandiMarketPriceDto>>> RecordMandiPrice([FromBody] RecordMandiPriceRequest request, CancellationToken ct)
    {
        var price = await _seasonCommodityService.RecordMandiPriceAsync(request, ct);
        return OkResponse(price);
    }

    // --- Weighbridge Tickets ---
    [HttpGet("weighbridge-tickets")]
    public async Task<ActionResult<ApiResponse<List<WeighbridgeTicketDto>>>> GetWeighbridgeTickets(CancellationToken ct)
    {
        var tickets = await _harvestService.GetWeighbridgeTicketsAsync(ct);
        return OkResponse(tickets);
    }

    [HttpGet("weighbridge-tickets/{id}")]
    public async Task<ActionResult<ApiResponse<WeighbridgeTicketDto>>> GetWeighbridgeTicket(Guid id, CancellationToken ct)
    {
        var ticket = await _harvestService.GetWeighbridgeTicketByIdAsync(id, ct);
        return OkResponse(ticket);
    }

    [HttpPost("weighbridge-tickets")]
    public async Task<ActionResult<ApiResponse<WeighbridgeTicketDto>>> CreateWeighbridgeTicket([FromBody] CreateWeighbridgeTicketRequest request, CancellationToken ct)
    {
        var ticket = await _harvestService.CreateWeighbridgeTicketAsync(request, ct);
        return OkResponse(ticket);
    }

    [HttpPut("weighbridge-tickets/{id}/tare")]
    public async Task<ActionResult<ApiResponse<WeighbridgeTicketDto>>> UpdateTareWeight(Guid id, [FromBody] UpdateTareWeightRequest request, CancellationToken ct)
    {
        var ticket = await _harvestService.UpdateTareWeightAsync(id, request.TareWeightKg, ct);
        return OkResponse(ticket);
    }

    // --- Harvest Lots ---
    [HttpGet("harvest-lots")]
    public async Task<ActionResult<ApiResponse<List<HarvestLotDto>>>> GetHarvestLots(
        [FromQuery] LotStatus? status,
        [FromQuery] Guid? seasonId,
        [FromQuery] Guid? commodityId,
        CancellationToken ct)
    {
        var lots = await _harvestService.GetHarvestLotsAsync(status, seasonId, commodityId, ct);
        return OkResponse(lots);
    }

    [HttpGet("harvest-lots/{id}")]
    public async Task<ActionResult<ApiResponse<HarvestLotDto>>> GetHarvestLot(Guid id, CancellationToken ct)
    {
        var lot = await _harvestService.GetHarvestLotByIdAsync(id, ct);
        return OkResponse(lot);
    }

    [HttpPost("harvest-lots")]
    public async Task<ActionResult<ApiResponse<HarvestLotDto>>> CreateHarvestLot([FromBody] CreateHarvestLotRequest request, CancellationToken ct)
    {
        var lot = await _harvestService.CreateHarvestLotAsync(request, ct);
        return OkResponse(lot);
    }

    [HttpPut("harvest-lots/{id}/inspect")]
    public async Task<ActionResult<ApiResponse<HarvestLotDto>>> InspectHarvestLot(Guid id, [FromBody] InspectHarvestLotRequest request, CancellationToken ct)
    {
        var lot = await _harvestService.InspectLotQualityAsync(id, request, ct);
        return OkResponse(lot);
    }

    [HttpPost("harvest-lots/{id}/allocate")]
    public async Task<ActionResult<ApiResponse<HarvestLotDto>>> AllocateLotStorage(Guid id, [FromBody] AllocateHarvestLotStorageRequest request, CancellationToken ct)
    {
        var lot = await _harvestService.AllocateStorageBinAsync(id, request, ct);
        return OkResponse(lot);
    }

    [HttpPost("harvest-lots/{id}/process")]
    public async Task<ActionResult<ApiResponse<HarvestLotDto>>> MarkLotProcessed(Guid id, CancellationToken ct)
    {
        var lot = await _harvestService.MarkLotProcessedAsync(id, ct);
        return OkResponse(lot);
    }

    [HttpPost("harvest-lots/{id}/dispatch")]
    public async Task<ActionResult<ApiResponse<HarvestLotDto>>> MarkLotDispatched(Guid id, CancellationToken ct)
    {
        var lot = await _harvestService.MarkLotDispatchedAsync(id, ct);
        return OkResponse(lot);
    }

    // --- Storage Bins ---
    [HttpGet("storage-bins")]
    public async Task<ActionResult<ApiResponse<List<StorageBinDto>>>> GetStorageBins(
        [FromQuery] StorageType? type,
        [FromQuery] bool? operationalOnly,
        CancellationToken ct)
    {
        var bins = await _storageService.GetStorageBinsAsync(type, operationalOnly, ct);
        return OkResponse(bins);
    }

    [HttpGet("storage-bins/{id}")]
    public async Task<ActionResult<ApiResponse<StorageBinDto>>> GetStorageBin(Guid id, CancellationToken ct)
    {
        var bin = await _storageService.GetStorageBinByIdAsync(id, ct);
        return OkResponse(bin);
    }

    [HttpPost("storage-bins")]
    public async Task<ActionResult<ApiResponse<StorageBinDto>>> CreateStorageBin([FromBody] CreateStorageBinRequest request, CancellationToken ct)
    {
        var bin = await _storageService.CreateStorageBinAsync(request, ct);
        return OkResponse(bin);
    }

    [HttpPut("storage-bins/{id}/targets")]
    public async Task<ActionResult<ApiResponse<StorageBinDto>>> UpdateStorageTargets(Guid id, [FromBody] UpdateStorageTargetsRequest request, CancellationToken ct)
    {
        var bin = await _storageService.UpdateTargetsAsync(id, request, ct);
        return OkResponse(bin);
    }

    [HttpPost("storage-bins/{id}/status")]
    public async Task<ActionResult<ApiResponse<StorageBinDto>>> SetStorageBinStatus(Guid id, [FromQuery] bool isOperational, CancellationToken ct)
    {
        var bin = await _storageService.SetOperationalAsync(id, isOperational, ct);
        return OkResponse(bin);
    }

    // --- Storage Environmental Logs ---
    [HttpGet("environmental-logs")]
    public async Task<ActionResult<ApiResponse<List<StorageEnvironmentalLogDto>>>> GetEnvironmentalLogs([FromQuery] Guid? binId, CancellationToken ct)
    {
        var logs = await _storageService.GetEnvironmentalLogsAsync(binId, ct);
        return OkResponse(logs);
    }

    [HttpPost("environmental-logs")]
    public async Task<ActionResult<ApiResponse<StorageEnvironmentalLogDto>>> LogEnvironment([FromBody] LogStorageEnvironmentRequest request, CancellationToken ct)
    {
        var log = await _storageService.LogEnvironmentAsync(request, ct);
        return OkResponse(log);
    }
}
