using BusinessManagement.Modules.Retail.DTOs;

namespace BusinessManagement.Modules.Retail.Services;

public interface IPosCatalogService
{
    Task<PosProductScanDto?> ScanProductAsync(string barcodeOrCode, Guid warehouseId, CancellationToken cancellationToken = default);
    Task<List<PosProductScanDto>> SearchProductsAsync(string? query, Guid warehouseId, int limit = 20, CancellationToken cancellationToken = default);
    Task<List<PosPromotionDto>> GetActivePromotionsAsync(CancellationToken cancellationToken = default);
    Task<PosPromotionDto> CreatePromotionAsync(CreatePosPromotionRequest request, CancellationToken cancellationToken = default);
    Task<CustomerLoyaltyDto?> GetCustomerLoyaltyAsync(string phoneOrCustomerId, CancellationToken cancellationToken = default);
    Task<CustomerLoyaltyDto> EnrollCustomerLoyaltyAsync(Guid customerId, string customerName, string phoneNumber, decimal initialPoints = 0m, CancellationToken cancellationToken = default);
}
