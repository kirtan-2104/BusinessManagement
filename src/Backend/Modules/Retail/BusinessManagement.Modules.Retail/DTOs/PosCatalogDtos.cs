using BusinessManagement.Modules.Retail.Entities;

namespace BusinessManagement.Modules.Retail.DTOs;

public record PosProductScanDto(
    Guid ProductId,
    string Code,
    string Name,
    string? Barcode,
    string UnitCode,
    decimal SellingPrice,
    decimal AvailableStock,
    decimal TaxRate,
    decimal PromotionalDiscount,
    decimal FinalPrice
);

public record PosRegisterDto(
    Guid Id,
    Guid BranchId,
    string RegisterCode,
    string Name,
    Guid DefaultWarehouseId,
    bool IsActive
);

public record CreatePosRegisterRequest(
    Guid BranchId,
    string RegisterCode,
    string Name,
    Guid DefaultWarehouseId
);

public record PosPromotionDto(
    Guid Id,
    string PromoCode,
    string Title,
    PromotionType PromotionType,
    decimal DiscountValue,
    decimal MinimumSpend,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive
);

public record CreatePosPromotionRequest(
    string PromoCode,
    string Title,
    PromotionType PromotionType,
    decimal DiscountValue,
    decimal MinimumSpend,
    DateTime StartDate,
    DateTime EndDate
);

public record CustomerLoyaltyDto(
    Guid CustomerId,
    string CustomerName,
    string PhoneNumber,
    decimal PointsBalance,
    decimal LifetimePointsEarned,
    decimal LifetimePointsRedeemed
);
