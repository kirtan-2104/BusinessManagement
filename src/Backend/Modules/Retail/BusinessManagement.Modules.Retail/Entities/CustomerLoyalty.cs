using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Retail.Entities;

public class CustomerLoyalty : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public decimal PointsBalance { get; private set; }
    public decimal LifetimePointsEarned { get; private set; }
    public decimal LifetimePointsRedeemed { get; private set; }

    // Audit
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected CustomerLoyalty() { }

    public CustomerLoyalty(
        Guid id,
        Guid tenantId,
        Guid customerId,
        string customerName,
        string phoneNumber,
        decimal initialPoints = 0m) : base(id)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("CustomerName cannot be empty.", nameof(customerName));

        TenantId = tenantId;
        CustomerId = customerId;
        CustomerName = customerName.Trim();
        PhoneNumber = phoneNumber?.Trim() ?? string.Empty;
        PointsBalance = Math.Max(0m, initialPoints);
        LifetimePointsEarned = Math.Max(0m, initialPoints);
        LifetimePointsRedeemed = 0m;
    }

    public decimal EarnPoints(decimal eligibleAmount, decimal earnRatePer100 = 1m)
    {
        if (eligibleAmount <= 0) return 0m;
        var points = Math.Floor(eligibleAmount / 100m) * earnRatePer100;
        if (points > 0)
        {
            PointsBalance += points;
            LifetimePointsEarned += points;
        }
        return points;
    }

    public void RedeemPoints(decimal pointsToRedeem)
    {
        if (pointsToRedeem <= 0)
            throw new ArgumentException("Points to redeem must be greater than zero.", nameof(pointsToRedeem));
        if (pointsToRedeem > PointsBalance)
            throw new InvalidOperationException($"Insufficient loyalty points balance ({PointsBalance}). Cannot redeem {pointsToRedeem}.");

        PointsBalance -= pointsToRedeem;
        LifetimePointsRedeemed += pointsToRedeem;
    }
}
