using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Modules.MasterData.DTOs;

public record ProductDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? CategoryId,
    string? CategoryName,
    string? HsnCode,
    string BaseUnitCode,
    string? SecondaryUnitCode,
    decimal? ConversionFactor,
    decimal PurchasePrice,
    string PurchaseCurrency,
    decimal SellingPrice,
    string SellingCurrency,
    decimal GstRatePercent,
    bool AllowNegativeStock,
    bool IsActive,
    string AttributesJson,
    DateTime CreatedAt);

public record ProductFilter(
    string? Search = null,
    Guid? CategoryId = null,
    string? BaseUnit = null,
    bool? IsActive = null);

public record CreateProductRequest(
    string Code,
    string Name,
    string BaseUnitCode,
    decimal PurchasePrice,
    decimal SellingPrice,
    string CurrencyCode = "INR",
    string? Description = null,
    Guid? CategoryId = null,
    string? HsnCode = null,
    string? SecondaryUnitCode = null,
    decimal? ConversionFactor = null,
    decimal GstRatePercent = 18.00m,
    bool AllowNegativeStock = false,
    string? AttributesJson = null);

public record UpdateProductRequest(
    string Name,
    string? Description,
    Guid? CategoryId,
    string? HsnCode,
    string? SecondaryUnitCode,
    decimal? ConversionFactor,
    decimal GstRatePercent,
    bool AllowNegativeStock,
    string? AttributesJson);

public record UpdatePricingRequest(
    decimal PurchasePrice,
    decimal SellingPrice,
    string? CurrencyCode = null);

public record UpdateUnitConversionRequest(
    string? SecondaryUnitCode,
    decimal? ConversionFactor);

public record UnitConversionCalculationRequest(
    decimal Quantity,
    string FromUnitCode);

public record UnitConversionCalculationResult(
    decimal BaseQuantity,
    string BaseUnitCode,
    decimal? ConvertedQuantity,
    string? TargetUnitCode);
