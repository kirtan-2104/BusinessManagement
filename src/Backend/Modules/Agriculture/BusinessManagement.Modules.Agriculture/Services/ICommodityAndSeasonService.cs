using BusinessManagement.Modules.Agriculture.DTOs;
using BusinessManagement.Modules.Agriculture.Entities;

namespace BusinessManagement.Modules.Agriculture.Services;

public interface ICommodityAndSeasonService
{
    // Seasons
    Task<List<CropSeasonDto>> GetSeasonsAsync(bool? activeOnly = null, CancellationToken cancellationToken = default);
    Task<CropSeasonDto> GetSeasonByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CropSeasonDto> CreateSeasonAsync(CreateCropSeasonRequest request, CancellationToken cancellationToken = default);
    Task<CropSeasonDto> UpdateSeasonAsync(Guid id, UpdateCropSeasonRequest request, CancellationToken cancellationToken = default);
    Task<CropSeasonDto> SetSeasonActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);

    // Commodities
    Task<List<CommodityDto>> GetCommoditiesAsync(CommodityCategory? category = null, CancellationToken cancellationToken = default);
    Task<CommodityDto> GetCommodityByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CommodityDto> CreateCommodityAsync(CreateCommodityRequest request, CancellationToken cancellationToken = default);
    Task<CommodityDto> UpdateCommodityAsync(Guid id, UpdateCommodityRequest request, CancellationToken cancellationToken = default);

    // Mandi Market Pricing
    Task<List<MandiMarketPriceDto>> GetMandiPricesAsync(Guid? commodityId = null, DateTime? date = null, CancellationToken cancellationToken = default);
    Task<MandiMarketPriceDto> RecordMandiPriceAsync(RecordMandiPriceRequest request, CancellationToken cancellationToken = default);
}
