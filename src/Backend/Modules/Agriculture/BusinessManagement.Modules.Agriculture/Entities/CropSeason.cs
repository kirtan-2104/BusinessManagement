using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Modules.Agriculture.Entities;

public class CropSeason : Entity<Guid>, ITenantScopedEntity, IAuditableEntity
{
    public Guid TenantId { get; set; }
    public string SeasonName { get; private set; } = string.Empty;
    public SeasonType SeasonType { get; private set; } = SeasonType.Kharif;
    public int Year { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    protected CropSeason() : base(Guid.NewGuid()) { }

    public CropSeason(
        Guid id,
        Guid tenantId,
        string seasonName,
        SeasonType seasonType,
        int year,
        DateTime startDate,
        DateTime endDate,
        string? description = null) : base(id == Guid.Empty ? Guid.NewGuid() : id)
    {
        TenantId = tenantId;
        SeasonName = seasonName;
        SeasonType = seasonType;
        Year = year;
        StartDate = startDate;
        EndDate = endDate;
        Description = description;
        IsActive = true;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Close()
    {
        IsActive = false;
    }

    public void UpdateDetails(string seasonName, SeasonType seasonType, int year, DateTime startDate, DateTime endDate, string? description)
    {
        SeasonName = seasonName;
        SeasonType = seasonType;
        Year = year;
        StartDate = startDate;
        EndDate = endDate;
        Description = description;
    }
}
