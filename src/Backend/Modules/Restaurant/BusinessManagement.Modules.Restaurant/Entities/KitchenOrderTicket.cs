using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class KitchenOrderTicket : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    private readonly List<KotItem> _items = new();

    public Guid TenantId { get; set; }
    public string KotNumber { get; private set; } = string.Empty;
    public Guid OrderId { get; private set; }
    public string TableNumber { get; private set; } = string.Empty;
    public PreparationStation Station { get; private set; }
    public KotStatus Status { get; private set; } = KotStatus.Placed;
    public DateTime FiredAt { get; private set; } = DateTime.UtcNow;
    public DateTime? PreparationStartedAt { get; private set; }
    public DateTime? ReadyAt { get; private set; }
    public DateTime? ServedAt { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<KotItem> Items => _items.AsReadOnly();

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected KitchenOrderTicket() : base(Guid.NewGuid()) { }

    public KitchenOrderTicket(
        Guid id,
        Guid tenantId,
        string kotNumber,
        Guid orderId,
        string tableNumber,
        PreparationStation station,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        KotNumber = kotNumber;
        OrderId = orderId;
        TableNumber = tableNumber;
        Station = station;
        Notes = notes;
        Status = KotStatus.Placed;
        FiredAt = DateTime.UtcNow;
    }

    public KotItem AddItem(Guid menuItemId, string itemName, int quantity, string? specialInstructions = null, Guid? itemId = null)
    {
        var item = new KotItem(
            itemId ?? Guid.NewGuid(),
            TenantId,
            Id,
            menuItemId,
            itemName,
            quantity,
            specialInstructions
        );
        _items.Add(item);
        return item;
    }

    public void StartPreparation()
    {
        if (Status == KotStatus.Placed)
        {
            Status = KotStatus.InPreparation;
            PreparationStartedAt = DateTime.UtcNow;
        }
    }

    public void MarkReady()
    {
        if (Status == KotStatus.Placed || Status == KotStatus.InPreparation)
        {
            Status = KotStatus.Ready;
            ReadyAt = DateTime.UtcNow;
        }
    }

    public void MarkServed()
    {
        if (Status != KotStatus.Cancelled)
        {
            Status = KotStatus.Served;
            ServedAt = DateTime.UtcNow;
        }
    }

    public void Cancel(string? reason = null)
    {
        Status = KotStatus.Cancelled;
        Notes = reason;
    }

    public int GetElapsedMinutes(DateTime currentUtc)
    {
        return (int)Math.Max(0, (currentUtc - FiredAt).TotalMinutes);
    }
}
