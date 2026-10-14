using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Customization.Entities;

public class LabelOverride : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public string Category { get; private set; } = string.Empty; // "Module", "Entity", "Field"
    public string Key { get; private set; } = string.Empty;      // e.g. "party.customer", "sales.order"
    public string DefaultValue { get; private set; } = string.Empty;
    public string CustomValue { get; private set; } = string.Empty;

    protected LabelOverride() { }

    public LabelOverride(
        Guid id,
        Guid tenantId,
        string category,
        string key,
        string defaultValue,
        string customValue) : base(id)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key is required.", nameof(key));
        if (string.IsNullOrWhiteSpace(customValue))
            throw new ArgumentException("Custom value is required.", nameof(customValue));

        TenantId = tenantId;
        Category = category.Trim();
        Key = key.Trim().ToLowerInvariant();
        DefaultValue = defaultValue.Trim();
        CustomValue = customValue.Trim();
    }

    public void Update(string customValue)
    {
        if (string.IsNullOrWhiteSpace(customValue))
            throw new ArgumentException("Custom value is required.", nameof(customValue));

        CustomValue = customValue.Trim();
    }
}
