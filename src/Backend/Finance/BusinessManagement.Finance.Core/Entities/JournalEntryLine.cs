using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Core.Entities;

public class JournalEntryLine : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; private set; }
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    public string? Description { get; private set; }

    // Navigations
    public JournalEntry JournalEntry { get; private set; } = null!;
    public Account Account { get; private set; } = null!;

    protected JournalEntryLine() { }

    public JournalEntryLine(
        Guid id,
        Guid tenantId,
        Guid journalEntryId,
        Guid accountId,
        decimal debit,
        decimal credit,
        string? description = null) : base(id)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("AccountId is required for journal line.", nameof(accountId));
        if (debit < 0)
            throw new ArgumentException("Debit amount cannot be negative.", nameof(debit));
        if (credit < 0)
            throw new ArgumentException("Credit amount cannot be negative.", nameof(credit));
        if (debit == 0 && credit == 0)
            throw new ArgumentException("A journal line must specify either a non-zero debit or credit amount.");
        if (debit > 0 && credit > 0)
            throw new ArgumentException("A journal line cannot have both debit and credit amounts.");

        TenantId = tenantId;
        JournalEntryId = journalEntryId;
        AccountId = accountId;
        Debit = Math.Round(debit, 2);
        Credit = Math.Round(credit, 2);
        Description = description?.Trim();
    }
}
