using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Core.Entities;

public class Account : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public AccountClassification Classification { get; private set; }
    public AccountCategory Category { get; private set; }
    public Guid? ParentAccountId { get; private set; }
    public string Currency { get; private set; } = "INR";
    public bool IsActive { get; private set; } = true;
    public bool IsSystemAccount { get; private set; }
    public bool IsReconciliationAccount { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = "SYSTEM";
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    // Navigations
    public Account? ParentAccount { get; private set; }
    public ICollection<Account> SubAccounts { get; private set; } = new List<Account>();

    protected Account() { }

    public Account(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        AccountClassification classification,
        AccountCategory category,
        string? description = null,
        Guid? parentAccountId = null,
        string currency = "INR",
        bool isSystemAccount = false,
        bool isReconciliationAccount = false) : base(id)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Account code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Account name cannot be empty.", nameof(name));

        TenantId = tenantId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description?.Trim();
        Classification = classification;
        Category = category;
        ParentAccountId = parentAccountId;
        Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant();
        IsActive = true;
        IsSystemAccount = isSystemAccount;
        IsReconciliationAccount = isReconciliationAccount;
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(string name, string? description, AccountCategory category, Guid? parentAccountId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Account name cannot be empty.", nameof(name));

        if (parentAccountId.HasValue && parentAccountId.Value == Id)
            throw new InvalidOperationException("An account cannot be its own parent.");

        Name = name.Trim();
        Description = description?.Trim();
        Category = category;
        ParentAccountId = parentAccountId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        if (IsSystemAccount)
            throw new InvalidOperationException("System control accounts cannot be deactivated.");
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }
}
