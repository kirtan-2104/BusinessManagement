using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Customization.Entities;

public class CustomFieldValue : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid EntityId { get; private set; } // ID of the referenced Product, Party, SalesOrder, etc.
    public Guid CustomFieldDefinitionId { get; private set; }
    public string? ValueString { get; private set; }
    public decimal? ValueNumber { get; private set; }
    public DateTime? ValueDate { get; private set; }
    public bool? ValueBoolean { get; private set; }

    public CustomFieldDefinition? Definition { get; private set; }

    protected CustomFieldValue() { }

    public CustomFieldValue(
        Guid id,
        Guid tenantId,
        Guid entityId,
        Guid customFieldDefinitionId,
        string? valueString = null,
        decimal? valueNumber = null,
        DateTime? valueDate = null,
        bool? valueBoolean = null) : base(id)
    {
        TenantId = tenantId;
        EntityId = entityId;
        CustomFieldDefinitionId = customFieldDefinitionId;
        ValueString = valueString;
        ValueNumber = valueNumber;
        ValueDate = valueDate;
        ValueBoolean = valueBoolean;
    }

    public void SetValue(string? valueString, decimal? valueNumber, DateTime? valueDate, bool? valueBoolean)
    {
        ValueString = valueString;
        ValueNumber = valueNumber;
        ValueDate = valueDate;
        ValueBoolean = valueBoolean;
    }
}
