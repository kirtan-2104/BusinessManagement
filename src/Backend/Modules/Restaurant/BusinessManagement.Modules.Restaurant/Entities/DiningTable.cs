using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Restaurant.Entities;

public class DiningTable : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string SectionName { get; private set; } = string.Empty;
    public string TableNumber { get; private set; } = string.Empty;
    public int SeatingCapacity { get; private set; }
    public TableStatus Status { get; private set; } = TableStatus.Available;
    public Guid? CurrentOrderId { get; private set; }
    public int PositionX { get; private set; }
    public int PositionY { get; private set; }
    public string? Notes { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected DiningTable() : base(Guid.NewGuid()) { }

    public DiningTable(
        Guid id,
        Guid tenantId,
        string sectionName,
        string tableNumber,
        int seatingCapacity,
        int positionX = 0,
        int positionY = 0,
        string? notes = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        SectionName = sectionName;
        TableNumber = tableNumber;
        SeatingCapacity = seatingCapacity > 0 ? seatingCapacity : 2;
        PositionX = positionX;
        PositionY = positionY;
        Notes = notes;
        Status = TableStatus.Available;
    }

    public void Occupy(Guid orderId)
    {
        CurrentOrderId = orderId;
        Status = TableStatus.Occupied;
    }

    public void RequestBill()
    {
        Status = TableStatus.BillRequested;
    }

    public void MarkNeedsCleaning()
    {
        CurrentOrderId = null;
        Status = TableStatus.CleaningRequired;
    }

    public void Vacate()
    {
        CurrentOrderId = null;
        Status = TableStatus.Available;
    }

    public void Reserve()
    {
        Status = TableStatus.Reserved;
    }

    public void UpdatePosition(int x, int y)
    {
        PositionX = x;
        PositionY = y;
    }

    public void UpdateDetails(string sectionName, string tableNumber, int seatingCapacity, string? notes)
    {
        SectionName = sectionName;
        TableNumber = tableNumber;
        SeatingCapacity = seatingCapacity > 0 ? seatingCapacity : 2;
        Notes = notes;
    }
}
