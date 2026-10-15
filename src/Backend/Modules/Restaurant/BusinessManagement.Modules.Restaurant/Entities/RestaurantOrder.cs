using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class RestaurantOrder : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<RestaurantOrderItem> _items = new();
    private readonly List<KitchenOrderTicket> _kots = new();

    public Guid TenantId { get; set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public OrderType OrderType { get; private set; } = OrderType.DineIn;
    public Guid? TableId { get; private set; }
    public string? TableNumber { get; private set; }
    public int GuestCount { get; private set; }
    public Guid ServerUserId { get; private set; }
    public string ServerUserName { get; private set; } = string.Empty;
    public RestaurantOrderStatus Status { get; private set; } = RestaurantOrderStatus.Open;
    public DateTime PlacedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal ServiceChargePercent { get; private set; }
    public decimal ServiceChargeAmount { get; private set; }
    public decimal TipAmount { get; private set; }
    public decimal GrandTotal { get; private set; }

    public string? CustomerName { get; private set; }
    public string? CustomerPhone { get; private set; }
    public string? Notes { get; private set; }
    public Guid? SalesInvoiceId { get; private set; }

    public IReadOnlyCollection<RestaurantOrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<KitchenOrderTicket> Kots => _kots.AsReadOnly();

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected RestaurantOrder() : base(Guid.NewGuid()) { }

    public RestaurantOrder(
        Guid id,
        Guid tenantId,
        string orderNumber,
        OrderType orderType,
        Guid? tableId,
        string? tableNumber,
        int guestCount,
        Guid serverUserId,
        string serverUserName,
        string? customerName = null,
        string? customerPhone = null,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        OrderNumber = orderNumber;
        OrderType = orderType;
        TableId = tableId;
        TableNumber = tableNumber;
        GuestCount = guestCount > 0 ? guestCount : 1;
        ServerUserId = serverUserId;
        ServerUserName = serverUserName;
        CustomerName = customerName;
        CustomerPhone = customerPhone;
        Notes = notes;
        Status = RestaurantOrderStatus.Open;
        PlacedAt = DateTime.UtcNow;
    }

    public RestaurantOrderItem AddItem(
        Guid menuItemId,
        string itemName,
        int quantity,
        decimal unitPrice,
        decimal taxRatePercent,
        PreparationStation preparationStation,
        string? specialInstructions = null,
        Guid? itemId = null)
    {
        var existingUnfired = _items.FirstOrDefault(i =>
            !i.IsFiredToKitchen &&
            i.MenuItemId == menuItemId &&
            i.SpecialInstructions == specialInstructions);

        if (existingUnfired != null)
        {
            existingUnfired.UpdateQuantity(existingUnfired.Quantity + quantity);
            RecalculateTotals();
            return existingUnfired;
        }

        var item = new RestaurantOrderItem(
            itemId ?? Guid.NewGuid(),
            TenantId,
            Id,
            menuItemId,
            itemName,
            quantity,
            unitPrice,
            taxRatePercent,
            preparationStation,
            specialInstructions
        );

        _items.Add(item);
        RecalculateTotals();
        return item;
    }

    public void UpdateItemQuantity(Guid itemId, int quantity)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item != null && !item.IsFiredToKitchen)
        {
            if (quantity <= 0)
            {
                _items.Remove(item);
            }
            else
            {
                item.UpdateQuantity(quantity);
            }
            RecalculateTotals();
        }
    }

    public void RemoveItem(Guid itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);
        if (item != null && !item.IsFiredToKitchen)
        {
            _items.Remove(item);
            RecalculateTotals();
        }
    }

    public List<KitchenOrderTicket> FireUnfiredItemsToKots(Func<PreparationStation, string> kotNumberGenerator)
    {
        var unfiredItems = _items.Where(i => !i.IsFiredToKitchen).ToList();
        if (!unfiredItems.Any()) return new List<KitchenOrderTicket>();

        var newKots = new List<KitchenOrderTicket>();
        var stationGroups = unfiredItems.GroupBy(i => i.PreparationStation);

        foreach (var group in stationGroups)
        {
            var station = group.Key;
            var kotNumber = kotNumberGenerator(station);
            var kot = new KitchenOrderTicket(
                Guid.NewGuid(),
                TenantId,
                kotNumber,
                Id,
                TableNumber ?? "Takeaway",
                station,
                $"Order {OrderNumber}"
            );

            foreach (var item in group)
            {
                kot.AddItem(item.MenuItemId, item.ItemName, item.Quantity, item.SpecialInstructions);
                item.MarkFired(kot.Id);
            }

            _kots.Add(kot);
            newKots.Add(kot);
        }

        if (Status == RestaurantOrderStatus.Open)
        {
            Status = RestaurantOrderStatus.KitchenSent;
        }

        return newKots;
    }

    public void RecalculateTotals(
        decimal? discountPercent = null,
        decimal? discountAmount = null,
        decimal? serviceChargePercent = null,
        decimal? tipAmount = null)
    {
        SubTotal = _items.Sum(i => i.Quantity * i.UnitPrice);
        TaxTotal = _items.Sum(i => i.TaxAmount);

        if (discountPercent.HasValue) DiscountPercent = Math.Clamp(discountPercent.Value, 0, 100);
        if (discountAmount.HasValue) DiscountAmount = Math.Max(0, discountAmount.Value);
        else if (DiscountPercent > 0) DiscountAmount = Math.Round(SubTotal * (DiscountPercent / 100m), 2);

        if (serviceChargePercent.HasValue) ServiceChargePercent = Math.Max(0, serviceChargePercent.Value);
        ServiceChargeAmount = Math.Round((SubTotal - DiscountAmount) * (ServiceChargePercent / 100m), 2);

        if (tipAmount.HasValue) TipAmount = Math.Max(0, tipAmount.Value);

        GrandTotal = Math.Max(0, SubTotal + TaxTotal - DiscountAmount + ServiceChargeAmount + TipAmount);
    }

    public void RequestBill()
    {
        if (Status != RestaurantOrderStatus.Paid && Status != RestaurantOrderStatus.Cancelled)
        {
            Status = RestaurantOrderStatus.ReadyForBilling;
        }
    }

    public void MarkBilled()
    {
        Status = RestaurantOrderStatus.Billed;
    }

    public void Settle(Guid salesInvoiceId)
    {
        SalesInvoiceId = salesInvoiceId;
        Status = RestaurantOrderStatus.Paid;
        ClosedAt = DateTime.UtcNow;
    }

    public void Cancel(string? reason = null)
    {
        Status = RestaurantOrderStatus.Cancelled;
        ClosedAt = DateTime.UtcNow;
        Notes = reason;
        foreach (var kot in _kots)
        {
            if (kot.Status != KotStatus.Served)
            {
                kot.Cancel("Order Cancelled");
            }
        }
    }

    public void ChangeTable(Guid newTableId, string newTableNumber)
    {
        TableId = newTableId;
        TableNumber = newTableNumber;
    }
}
