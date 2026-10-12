using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.MasterData.Entities;

/// <summary>
/// Product / item entity.
/// Supports dual-unit conversion (weight KG vs piece/bag count) for trading & manufacturing,
/// multi-currency pricing, HSN tax classification, and dynamic attribute JSON.
/// </summary>
public class Product : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid? CategoryId { get; private set; }
    public string? HsnCode { get; private set; } // HSN/SAC code for GST classification

    // Dual-unit inventory tracking
    public string BaseUnitCode { get; private set; } = "KG";
    public string? SecondaryUnitCode { get; private set; } // e.g. "BAG" or "MT"
    public decimal? ConversionFactor { get; private set; } // e.g. 1 BAG = 25 KG

    // Multi-currency pricing
    public decimal PurchasePrice { get; private set; }
    public string PurchaseCurrency { get; private set; } = "INR";
    public decimal SellingPrice { get; private set; }
    public string SellingCurrency { get; private set; } = "INR";

    // Tax rate %
    public decimal GstRatePercent { get; private set; } = 18.00m;

    // Inventory flags
    public bool AllowNegativeStock { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Dynamic attributes JSON (grade, density, melt index, color, custom fields)
    public string AttributesJson { get; private set; } = "{}";

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigation
    public ProductCategory? Category { get; private set; }

    protected Product() { }

    public Product(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        string baseUnitCode,
        decimal purchasePrice,
        decimal sellingPrice,
        string currencyCode = "INR",
        Guid? categoryId = null,
        string? hsnCode = null,
        decimal gstRatePercent = 18.00m,
        bool allowNegativeStock = false) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Product code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(baseUnitCode))
            throw new ArgumentException("Base unit code cannot be empty.", nameof(baseUnitCode));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        BaseUnitCode = baseUnitCode.Trim().ToUpperInvariant();
        PurchasePrice = purchasePrice;
        PurchaseCurrency = currencyCode.Trim().ToUpperInvariant();
        SellingPrice = sellingPrice;
        SellingCurrency = currencyCode.Trim().ToUpperInvariant();
        CategoryId = categoryId;
        HsnCode = hsnCode?.Trim();
        GstRatePercent = gstRatePercent;
        AllowNegativeStock = allowNegativeStock;
        IsActive = true;
    }

    public void SetSecondaryUnit(string? secondaryUnitCode, decimal? conversionFactor)
    {
        SecondaryUnitCode = secondaryUnitCode?.Trim().ToUpperInvariant();
        ConversionFactor = conversionFactor;
    }

    public void UpdatePrices(decimal purchasePrice, decimal sellingPrice, string? currency = null)
    {
        PurchasePrice = purchasePrice;
        SellingPrice = sellingPrice;
        if (!string.IsNullOrWhiteSpace(currency))
        {
            PurchaseCurrency = currency.Trim().ToUpperInvariant();
            SellingCurrency = currency.Trim().ToUpperInvariant();
        }
    }

    public void SetAttributes(string attributesJson)
    {
        AttributesJson = string.IsNullOrWhiteSpace(attributesJson) ? "{}" : attributesJson;
    }

    public void UpdateDetails(
        string name,
        string? description,
        Guid? categoryId,
        string? hsnCode,
        decimal gstRatePercent,
        bool allowNegativeStock)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name cannot be empty.", nameof(name));

        Name = name.Trim();
        Description = description?.Trim();
        CategoryId = categoryId;
        HsnCode = hsnCode?.Trim();
        GstRatePercent = gstRatePercent;
        AllowNegativeStock = allowNegativeStock;
    }

    public decimal? ConvertToSecondaryUnit(decimal baseQuantity)
    {
        if (!ConversionFactor.HasValue || ConversionFactor.Value <= 0)
            return null;

        return Math.Round(baseQuantity / ConversionFactor.Value, 4);
    }

    public decimal? ConvertToBaseUnit(decimal secondaryQuantity)
    {
        if (!ConversionFactor.HasValue || ConversionFactor.Value <= 0)
            return null;

        return Math.Round(secondaryQuantity * ConversionFactor.Value, 4);
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
