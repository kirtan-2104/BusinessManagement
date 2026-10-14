using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Customization.Entities;

public class CustomFieldDefinition : Entity<Guid>, ITenantScopedEntity, ISoftDeletable
{
    public Guid TenantId { get; set; }
    public string EntityType { get; private set; } = string.Empty; // e.g. "Product", "Party", "SalesOrder", "PurchaseOrder"
    public string FieldName { get; private set; } = string.Empty;
    public string Label { get; private set; } = string.Empty;
    public CustomFieldType FieldType { get; private set; }
    public bool IsRequired { get; private set; }
    public string? DefaultValue { get; private set; }
    public string? OptionsJson { get; private set; } // JSON array of strings for Select field type
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    protected CustomFieldDefinition() { }

    public CustomFieldDefinition(
        Guid id,
        Guid tenantId,
        string entityType,
        string fieldName,
        string label,
        CustomFieldType fieldType,
        bool isRequired = false,
        string? defaultValue = null,
        string? optionsJson = null,
        int sortOrder = 0) : base(id)
    {
        if (string.IsNullOrWhiteSpace(entityType))
            throw new ArgumentException("Entity type is required.", nameof(entityType));
        if (string.IsNullOrWhiteSpace(fieldName))
            throw new ArgumentException("Field name is required.", nameof(fieldName));
        if (string.IsNullOrWhiteSpace(label))
            throw new ArgumentException("Label is required.", nameof(label));

        TenantId = tenantId;
        EntityType = entityType.Trim();
        FieldName = fieldName.Trim().ToLowerInvariant();
        Label = label.Trim();
        FieldType = fieldType;
        IsRequired = isRequired;
        DefaultValue = defaultValue;
        OptionsJson = optionsJson;
        SortOrder = sortOrder;
        IsActive = true;
    }

    public void Update(string label, bool isRequired, string? defaultValue, string? optionsJson, int sortOrder, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(label))
            throw new ArgumentException("Label is required.", nameof(label));

        Label = label.Trim();
        IsRequired = isRequired;
        DefaultValue = defaultValue;
        OptionsJson = optionsJson;
        SortOrder = sortOrder;
        IsActive = isActive;
    }
}
