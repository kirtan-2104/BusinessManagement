using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Finance.Core.Entities;

public class JournalEntry : Entity<Guid>, ITenantScopedEntity, IAuditableEntity, ISoftDeletable
{
    private readonly List<JournalEntryLine> _lines = new();

    public Guid TenantId { get; private set; }
    public Guid BranchId { get; private set; }
    public string EntryNumber { get; private set; } = string.Empty;
    public DateTime Date { get; private set; }
    public DateTime? PostingDate { get; private set; }
    public JournalEntryStatus Status { get; private set; }
    public JournalSourceType SourceType { get; private set; }
    public Guid? SourceDocumentId { get; private set; }
    public string? SourceDocumentNumber { get; private set; }
    public string Narration { get; private set; } = string.Empty;
    public decimal TotalAmount { get; private set; }

    // Reversal Tracking
    public bool IsReversed { get; private set; }
    public DateTime? ReversedAt { get; private set; }
    public string? ReversedBy { get; private set; }
    public string? ReversalReason { get; private set; }
    public Guid? ReversingJournalEntryId { get; private set; }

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
    public IReadOnlyCollection<JournalEntryLine> Lines => _lines.AsReadOnly();

    protected JournalEntry() { }

    public JournalEntry(
        Guid id,
        Guid tenantId,
        Guid branchId,
        string entryNumber,
        DateTime date,
        string narration,
        JournalSourceType sourceType = JournalSourceType.Manual,
        Guid? sourceDocumentId = null,
        string? sourceDocumentNumber = null,
        JournalEntryStatus status = JournalEntryStatus.Draft) : base(id)
    {
        if (string.IsNullOrWhiteSpace(narration))
            throw new ArgumentException("Narration cannot be empty.", nameof(narration));

        TenantId = tenantId;
        BranchId = branchId;
        EntryNumber = entryNumber?.Trim().ToUpperInvariant() ?? string.Empty;
        Date = date.Date;
        Narration = narration.Trim();
        SourceType = sourceType;
        SourceDocumentId = sourceDocumentId;
        SourceDocumentNumber = sourceDocumentNumber?.Trim();
        Status = status;
        CreatedAt = DateTime.UtcNow;
    }

    public void AddLine(Guid accountId, decimal debit, decimal credit, string? description = null)
    {
        if (Status != JournalEntryStatus.Draft)
            throw new InvalidOperationException("Lines can only be added to a Draft journal entry.");

        var line = new JournalEntryLine(
            Guid.NewGuid(),
            TenantId,
            Id,
            accountId,
            debit,
            credit,
            description);

        _lines.Add(line);
        RecalculateTotal();
    }

    public void ClearLines()
    {
        if (Status != JournalEntryStatus.Draft)
            throw new InvalidOperationException("Lines can only be cleared from a Draft journal entry.");

        _lines.Clear();
        TotalAmount = 0;
    }

    private void RecalculateTotal()
    {
        var totalDebit = _lines.Sum(l => l.Debit);
        TotalAmount = totalDebit;
    }

    public void ValidateBalance()
    {
        if (_lines.Count < 2)
            throw new InvalidOperationException("A journal entry must contain at least 2 lines (double-entry requirement).");

        var totalDebit = _lines.Sum(l => l.Debit);
        var totalCredit = _lines.Sum(l => l.Credit);

        if (totalDebit <= 0)
            throw new InvalidOperationException("Total journal debit amount must be greater than zero.");

        if (Math.Abs(totalDebit - totalCredit) > 0.001m)
            throw new InvalidOperationException(
                $"Journal entry is unbalanced. Total Debits: {totalDebit:F2}, Total Credits: {totalCredit:F2}. Difference: {Math.Abs(totalDebit - totalCredit):F2}");
    }

    public void Post(string entryNumber, string postedBy, DateTime? postingDate = null)
    {
        if (Status == JournalEntryStatus.Posted)
            throw new InvalidOperationException("Journal entry is already posted.");
        if (Status == JournalEntryStatus.Reversed)
            throw new InvalidOperationException("Cannot post a reversed journal entry.");

        ValidateBalance();

        if (!string.IsNullOrWhiteSpace(entryNumber))
            EntryNumber = entryNumber.Trim().ToUpperInvariant();

        Status = JournalEntryStatus.Posted;
        PostingDate = (postingDate ?? DateTime.UtcNow).Date;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = postedBy;
    }

    public JournalEntry CreateOffsettingReversalEntry(
        Guid reversalId,
        string reversalEntryNumber,
        string reason,
        string reversedBy,
        DateTime reversalDate)
    {
        if (Status != JournalEntryStatus.Posted)
            throw new InvalidOperationException("Only posted journal entries can be reversed.");
        if (IsReversed)
            throw new InvalidOperationException("Journal entry is already reversed.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reversal reason is required.", nameof(reason));

        var reversalEntry = new JournalEntry(
            reversalId,
            TenantId,
            BranchId,
            reversalEntryNumber,
            reversalDate,
            $"Reversal of {EntryNumber}: {reason}",
            SourceType,
            Id,
            EntryNumber,
            JournalEntryStatus.Draft);

        // Swap Debits and Credits
        foreach (var line in _lines)
        {
            reversalEntry.AddLine(
                line.AccountId,
                debit: line.Credit,
                credit: line.Debit,
                description: $"Offsetting line: {line.Description}");
        }

        reversalEntry.Post(reversalEntryNumber, reversedBy, reversalDate);

        // Mark this original entry as reversed
        IsReversed = true;
        ReversedAt = DateTime.UtcNow;
        ReversedBy = reversedBy;
        ReversalReason = reason.Trim();
        ReversingJournalEntryId = reversalId;
        Status = JournalEntryStatus.Reversed;
        UpdatedAt = DateTime.UtcNow;
        UpdatedBy = reversedBy;

        return reversalEntry;
    }
}
