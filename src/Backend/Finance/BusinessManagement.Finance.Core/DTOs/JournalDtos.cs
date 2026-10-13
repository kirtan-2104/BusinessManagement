using BusinessManagement.Finance.Core.Entities;

namespace BusinessManagement.Finance.Core.DTOs;

public record JournalEntryLineDto(
    Guid Id,
    Guid AccountId,
    string AccountCode,
    string AccountName,
    decimal Debit,
    decimal Credit,
    string? Description);

public record JournalEntryDto(
    Guid Id,
    Guid BranchId,
    string EntryNumber,
    DateTime Date,
    DateTime? PostingDate,
    JournalEntryStatus Status,
    JournalSourceType SourceType,
    Guid? SourceDocumentId,
    string? SourceDocumentNumber,
    string Narration,
    decimal TotalAmount,
    bool IsReversed,
    DateTime? ReversedAt,
    string? ReversedBy,
    string? ReversalReason,
    Guid? ReversingJournalEntryId,
    DateTime CreatedAt,
    IReadOnlyList<JournalEntryLineDto> Lines);

public record CreateJournalEntryLineDto(
    Guid AccountId,
    decimal Debit,
    decimal Credit,
    string? Description = null);

public record CreateJournalEntryDto(
    Guid BranchId,
    DateTime Date,
    string Narration,
    List<CreateJournalEntryLineDto> Lines,
    JournalSourceType SourceType = JournalSourceType.Manual,
    Guid? SourceDocumentId = null,
    string? SourceDocumentNumber = null);

public record ReverseJournalEntryDto(
    string Reason);

public record JournalFilterDto(
    Guid? BranchId = null,
    JournalEntryStatus? Status = null,
    JournalSourceType? SourceType = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    Guid? AccountId = null,
    int Page = 1,
    int PageSize = 20);
