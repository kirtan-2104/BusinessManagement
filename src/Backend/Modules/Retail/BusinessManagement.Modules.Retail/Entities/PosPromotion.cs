using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class PosPromotion : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public string PromoCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public PromotionType PromotionType { get; private set; }
    public decimal DiscountValue { get; private set; }
    public decimal MinimumSpend { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected PosPromotion() { }

    public PosPromotion(
        Guid id,
        Guid tenantId,
        string promoCode,
        string title,
        PromotionType promotionType,
        decimal discountValue,
        decimal minimumSpend,
        DateTime startDate,
        DateTime endDate) : base(id)
    {
        if (string.IsNullOrWhiteSpace(promoCode))
            throw new ArgumentException("PromoCode cannot be empty.", nameof(promoCode));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be empty.", nameof(title));
        if (discountValue <= 0)
            throw new ArgumentException("DiscountValue must be greater than zero.", nameof(discountValue));
        if (startDate >= endDate)
            throw new ArgumentException("StartDate must be earlier than EndDate.", nameof(startDate));

        TenantId = tenantId;
        PromoCode = promoCode.Trim().ToUpperInvariant();
        Title = title.Trim();
        PromotionType = promotionType;
        DiscountValue = discountValue;
        MinimumSpend = minimumSpend;
        StartDate = startDate;
        EndDate = endDate;
        IsActive = true;
    }

    public bool IsValidAt(DateTime date, decimal cartSubtotal)
    {
        if (!IsActive) return false;
        if (date < StartDate || date > EndDate) return false;
        if (cartSubtotal < MinimumSpend) return false;
        return true;
    }

    public decimal CalculateDiscount(decimal cartSubtotal)
    {
        if (!IsValidAt(DateTime.UtcNow, cartSubtotal)) return 0m;

        if (PromotionType == PromotionType.PercentageDiscount)
        {
            var discount = Math.Round(cartSubtotal * (DiscountValue / 100m), 2);
            return Math.Min(discount, cartSubtotal);
        }
        else // FlatDiscount
        {
            return Math.Min(DiscountValue, cartSubtotal);
        }
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
