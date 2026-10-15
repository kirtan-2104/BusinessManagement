using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class RestaurantOrderItem : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid OrderId { get; private set; }
    public Guid MenuItemId { get; private set; }
    public string ItemName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRatePercent { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string? SpecialInstructions { get; private set; }
    public PreparationStation PreparationStation { get; private set; }
    public bool IsFiredToKitchen { get; private set; }
    public Guid? KotId { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected RestaurantOrderItem() : base(Guid.NewGuid()) { }

    public RestaurantOrderItem(
        Guid id,
        Guid tenantId,
        Guid orderId,
        Guid menuItemId,
        string itemName,
        int quantity,
        decimal unitPrice,
        decimal taxRatePercent = 0,
        PreparationStation preparationStation = PreparationStation.HotKitchen,
        string? specialInstructions = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        OrderId = orderId;
        MenuItemId = menuItemId;
        ItemName = itemName;
        Quantity = quantity > 0 ? quantity : 1;
        UnitPrice = unitPrice;
        TaxRatePercent = taxRatePercent;
        PreparationStation = preparationStation;
        SpecialInstructions = specialInstructions;
        IsFiredToKitchen = false;

        RecalculateAmounts();
    }

    public void UpdateQuantity(int quantity)
    {
        Quantity = quantity > 0 ? quantity : 1;
        RecalculateAmounts();
    }

    public void MarkFired(Guid kotId)
    {
        IsFiredToKitchen = true;
        KotId = kotId;
    }

    public void RecalculateAmounts()
    {
        var lineNet = Quantity * UnitPrice;
        TaxAmount = Math.Round(lineNet * (TaxRatePercent / 100m), 2);
        TotalPrice = lineNet + TaxAmount;
    }
}
