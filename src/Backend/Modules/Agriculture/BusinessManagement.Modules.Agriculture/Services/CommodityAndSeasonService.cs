using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Agriculture.Services;

public class CommodityAndSeasonService : ICommodityAndSeasonService
{
    private readonly AgricultureDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CommodityAndSeasonService(AgricultureDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<CropSeasonDto>> GetSeasonsAsync(bool? activeOnly = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CropSeasons.AsNoTracking();
        if (activeOnly.HasValue)
        {
            query = query.Where(s => s.IsActive == activeOnly.Value);
        }

        var list = await query.OrderByDescending(s => s.Year).ThenBy(s => s.StartDate).ToListAsync(cancellationToken);
        return list.Select(MapSeason).ToList();
    }

    public async Task<CropSeasonDto> GetSeasonByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var season = await _dbContext.CropSeasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Crop season with ID {id} was not found.");

        return MapSeason(season);
    }

    public async Task<CropSeasonDto> CreateSeasonAsync(CreateCropSeasonRequest request, CancellationToken cancellationToken = default)
    {
        var season = new CropSeason(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.SeasonName,
            request.SeasonType,
            request.Year,
            request.StartDate,
            request.EndDate,
            request.Description
        );

        _dbContext.CropSeasons.Add(season);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapSeason(season);
    }

    public async Task<CropSeasonDto> UpdateSeasonAsync(Guid id, UpdateCropSeasonRequest request, CancellationToken cancellationToken = default)
    {
        var season = await _dbContext.CropSeasons.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Crop season with ID {id} was not found.");

        season.UpdateDetails(request.SeasonName, request.SeasonType, request.Year, request.StartDate, request.EndDate, request.Description);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapSeason(season);
    }

    public async Task<CropSeasonDto> SetSeasonActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var season = await _dbContext.CropSeasons.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Crop season with ID {id} was not found.");

        if (isActive)
        {
            season.Activate();
        }
        else
        {
            season.Close();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapSeason(season);
    }

    public async Task<List<CommodityDto>> GetCommoditiesAsync(CommodityCategory? category = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Commodities.AsNoTracking();
        if (category.HasValue)
        {
            query = query.Where(c => c.Category == category.Value);
        }

        var list = await query.OrderBy(c => c.Name).ToListAsync(cancellationToken);
        return list.Select(MapCommodity).ToList();
    }

    public async Task<CommodityDto> GetCommodityByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var commodity = await _dbContext.Commodities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Commodity with ID {id} was not found.");

        return MapCommodity(commodity);
    }

    public async Task<CommodityDto> CreateCommodityAsync(CreateCommodityRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Commodities.AnyAsync(c => c.CommodityCode == request.CommodityCode, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException($"Commodity with code '{request.CommodityCode}' already exists.");
        }

        var commodity = new Commodity(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.CommodityCode,
            request.Name,
            request.Category,
            request.StandardUnit,
            request.MoistureTolerancePercentage,
            request.ForeignMatterTolerancePercentage,
            request.IsPerishable,
            request.Description
        );

        _dbContext.Commodities.Add(commodity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapCommodity(commodity);
    }

    public async Task<CommodityDto> UpdateCommodityAsync(Guid id, UpdateCommodityRequest request, CancellationToken cancellationToken = default)
    {
        var commodity = await _dbContext.Commodities.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Commodity with ID {id} was not found.");

        commodity.UpdateDetails(
            request.Name,
            request.Category,
            request.StandardUnit,
            request.MoistureTolerancePercentage,
            request.ForeignMatterTolerancePercentage,
            request.IsPerishable,
            request.Description
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapCommodity(commodity);
    }

    public async Task<List<MandiMarketPriceDto>> GetMandiPricesAsync(Guid? commodityId = null, DateTime? date = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MandiMarketPrices.AsNoTracking();
        if (commodityId.HasValue)
        {
            query = query.Where(p => p.CommodityId == commodityId.Value);
        }
        if (date.HasValue)
        {
            var targetDate = date.Value.Date;
            query = query.Where(p => p.PriceDate.Date == targetDate);
        }

        var list = await query.OrderByDescending(p => p.PriceDate).ToListAsync(cancellationToken);
        return list.Select(MapMandiPrice).ToList();
    }

    public async Task<MandiMarketPriceDto> RecordMandiPriceAsync(RecordMandiPriceRequest request, CancellationToken cancellationToken = default)
    {
        var commodity = await _dbContext.Commodities.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CommodityId, cancellationToken)
            ?? throw new NotFoundException($"Commodity with ID {request.CommodityId} was not found.");

        var price = new MandiMarketPrice(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.MandiMarketName,
            request.State,
            commodity.Id,
            commodity.Name,
            request.QualityGrade,
            request.PriceDate,
            request.MinPricePerQuintal,
            request.MaxPricePerQuintal,
            request.ModalPricePerQuintal,
            request.ArrivalsQuantityMT
        );

        _dbContext.MandiMarketPrices.Add(price);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapMandiPrice(price);
    }

    private static CropSeasonDto MapSeason(CropSeason s) => new(
        s.Id,
        s.SeasonName,
        s.SeasonType,
        s.Year,
        s.StartDate,
        s.EndDate,
        s.IsActive,
        s.Description
    );

    private static CommodityDto MapCommodity(Commodity c) => new(
        c.Id,
        c.CommodityCode,
        c.Name,
        c.Category,
        c.StandardUnit,
        c.MoistureTolerancePercentage,
        c.ForeignMatterTolerancePercentage,
        c.IsPerishable,
        c.Description
    );

    private static MandiMarketPriceDto MapMandiPrice(MandiMarketPrice p) => new(
        p.Id,
        p.MandiMarketName,
        p.State,
        p.CommodityId,
        p.CommodityName,
        p.QualityGrade,
        p.PriceDate,
        p.MinPricePerQuintal,
        p.MaxPricePerQuintal,
        p.ModalPricePerQuintal,
        p.ArrivalsQuantityMT
    );
}
