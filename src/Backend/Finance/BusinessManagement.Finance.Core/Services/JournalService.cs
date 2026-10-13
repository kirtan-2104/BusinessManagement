using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Core.Services;

public class JournalService : IJournalService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IPeriodService _periodService;

    public JournalService(
        FinanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IPeriodService periodService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _periodService = periodService;
    }

    public async Task<JournalEntryDto> CreateDraftJournalAsync(CreateJournalEntryDto dto, CancellationToken ct = default)
    {
        if (dto.Lines == null || dto.Lines.Count == 0)
            throw new ArgumentException("A journal entry must specify lines.", nameof(dto));

        await ValidateAccountsAsync(dto.Lines.Select(l => l.AccountId).Distinct(), ct);

        var tenantId = _tenantContext.TenantId;
        var entryNumber = $"DRAFT-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

        var journal = new JournalEntry(
            Guid.NewGuid(),
            tenantId,
            dto.BranchId,
            entryNumber,
            dto.Date,
            dto.Narration,
            dto.SourceType,
            dto.SourceDocumentId,
            dto.SourceDocumentNumber,
            JournalEntryStatus.Draft);

        foreach (var line in dto.Lines)
        {
            journal.AddLine(line.AccountId, line.Debit, line.Credit, line.Description);
        }

        _db.JournalEntries.Add(journal);
        await _db.SaveChangesAsync(ct);

        return (await GetJournalByIdAsync(journal.Id, ct))!;
    }

    public async Task<JournalEntryDto> PostJournalAsync(Guid id, CancellationToken ct = default)
    {
        var journal = await _db.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.Id == id, ct);

        if (journal == null)
            throw new KeyNotFoundException($"Journal entry '{id}' was not found.");

        if (journal.Status != JournalEntryStatus.Draft)
            throw new InvalidOperationException($"Only Draft journal entries can be posted. Current status: {journal.Status}.");

        // Validate Period is Open (BR-FIN-03)
        await _periodService.EnsurePeriodOpenAsync(journal.Date, ct);

        // Validate Balance (BR-FIN-01)
        journal.ValidateBalance();

        var entryNumber = await GenerateEntryNumberAsync(journal.Date, false, ct);
        var postedBy = _currentUserContext.UserId.ToString() ?? "SYSTEM";

        journal.Post(entryNumber, postedBy, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);

        return (await GetJournalByIdAsync(journal.Id, ct))!;
    }

    public async Task<JournalEntryDto> CreateAndPostJournalAsync(CreateJournalEntryDto dto, CancellationToken ct = default)
    {
        if (dto.Lines == null || dto.Lines.Count < 2)
            throw new ArgumentException("A journal entry must contain at least 2 lines.", nameof(dto));

        await ValidateAccountsAsync(dto.Lines.Select(l => l.AccountId).Distinct(), ct);

        // Validate Period is Open (BR-FIN-03)
        await _periodService.EnsurePeriodOpenAsync(dto.Date, ct);

        var tenantId = _tenantContext.TenantId;
        var entryNumber = await GenerateEntryNumberAsync(dto.Date, false, ct);
        var postedBy = _currentUserContext.UserId.ToString() ?? "SYSTEM";

        var journal = new JournalEntry(
            Guid.NewGuid(),
            tenantId,
            dto.BranchId,
            entryNumber,
            dto.Date,
            dto.Narration,
            dto.SourceType,
            dto.SourceDocumentId,
            dto.SourceDocumentNumber,
            JournalEntryStatus.Draft);

        foreach (var line in dto.Lines)
        {
            journal.AddLine(line.AccountId, line.Debit, line.Credit, line.Description);
        }

        // Post immediately
        journal.Post(entryNumber, postedBy, DateTime.UtcNow);

        _db.JournalEntries.Add(journal);
        await _db.SaveChangesAsync(ct);

        return (await GetJournalByIdAsync(journal.Id, ct))!;
    }

    public async Task<JournalEntryDto> ReverseJournalAsync(Guid id, ReverseJournalEntryDto dto, CancellationToken ct = default)
    {
        var journal = await _db.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.Id == id, ct);

        if (journal == null)
            throw new KeyNotFoundException($"Journal entry '{id}' was not found.");

        if (journal.Status != JournalEntryStatus.Posted)
            throw new InvalidOperationException("Only posted journal entries can be reversed (BR-FIN-02).");

        if (journal.IsReversed)
            throw new InvalidOperationException("This journal entry has already been reversed.");

        var reversalDate = DateTime.UtcNow.Date;

        // Ensure current reversal date is in an open period (BR-FIN-03)
        await _periodService.EnsurePeriodOpenAsync(reversalDate, ct);

        var reversalNumber = await GenerateEntryNumberAsync(reversalDate, true, ct);
        var reversedBy = _currentUserContext.UserId.ToString() ?? "SYSTEM";
        var reversalId = Guid.NewGuid();

        var reversalEntry = journal.CreateOffsettingReversalEntry(
            reversalId,
            reversalNumber,
            dto.Reason,
            reversedBy,
            reversalDate);

        _db.JournalEntries.Add(reversalEntry);
        await _db.SaveChangesAsync(ct);

        return (await GetJournalByIdAsync(reversalEntry.Id, ct))!;
    }

    public async Task<JournalEntryDto?> GetJournalByIdAsync(Guid id, CancellationToken ct = default)
    {
        var journal = await _db.JournalEntries
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account)
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == id, ct);

        return journal == null ? null : MapToDto(journal);
    }

    public async Task<PagedResult<JournalEntryDto>> GetJournalsAsync(JournalFilterDto filter, CancellationToken ct = default)
    {
        var query = _db.JournalEntries
            .Include(j => j.Lines)
                .ThenInclude(l => l.Account)
            .AsNoTracking();

        if (filter.BranchId.HasValue)
            query = query.Where(j => j.BranchId == filter.BranchId.Value);

        if (filter.Status.HasValue)
            query = query.Where(j => j.Status == filter.Status.Value);

        if (filter.SourceType.HasValue)
            query = query.Where(j => j.SourceType == filter.SourceType.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(j => j.Date >= filter.FromDate.Value.Date);

        if (filter.ToDate.HasValue)
            query = query.Where(j => j.Date <= filter.ToDate.Value.Date);

        if (filter.AccountId.HasValue)
            query = query.Where(j => j.Lines.Any(l => l.AccountId == filter.AccountId.Value));

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(j => j.Date)
            .ThenByDescending(j => j.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<JournalEntryDto>(dtos, totalCount, filter.Page, filter.PageSize);
    }

    private async Task ValidateAccountsAsync(IEnumerable<Guid> accountIds, CancellationToken ct)
    {
        var distinctIds = accountIds.ToList();
        var existingCount = await _db.Accounts
            .Where(a => distinctIds.Contains(a.Id) && a.IsActive)
            .CountAsync(ct);

        if (existingCount != distinctIds.Count)
            throw new InvalidOperationException("One or more referenced accounts do not exist or are inactive.");
    }

    private async Task<string> GenerateEntryNumberAsync(DateTime date, bool isReversal, CancellationToken ct)
    {
        var prefix = isReversal ? $"REV-{date:yyyyMM}-" : $"JE-{date:yyyyMM}-";
        var count = await _db.JournalEntries
            .IgnoreQueryFilters()
            .Where(j => j.TenantId == _tenantContext.TenantId && j.EntryNumber.StartsWith(prefix))
            .CountAsync(ct);

        return $"{prefix}{count + 1:D4}";
    }

    private static JournalEntryDto MapToDto(JournalEntry j) => new(
        j.Id,
        j.BranchId,
        j.EntryNumber,
        j.Date,
        j.PostingDate,
        j.Status,
        j.SourceType,
        j.SourceDocumentId,
        j.SourceDocumentNumber,
        j.Narration,
        j.TotalAmount,
        j.IsReversed,
        j.ReversedAt,
        j.ReversedBy,
        j.ReversalReason,
        j.ReversingJournalEntryId,
        j.CreatedAt,
        j.Lines.Select(l => new JournalEntryLineDto(
            l.Id,
            l.AccountId,
            l.Account?.Code ?? string.Empty,
            l.Account?.Name ?? string.Empty,
            l.Debit,
            l.Credit,
            l.Description)).ToList());
}
