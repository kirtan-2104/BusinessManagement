using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.SharedKernel.Application;

namespace BusinessManagement.Finance.Core.Services;

public interface IJournalService
{
    Task<JournalEntryDto> CreateDraftJournalAsync(CreateJournalEntryDto dto, CancellationToken ct = default);

    Task<JournalEntryDto> PostJournalAsync(Guid id, CancellationToken ct = default);

    Task<JournalEntryDto> CreateAndPostJournalAsync(CreateJournalEntryDto dto, CancellationToken ct = default);

    Task<JournalEntryDto> ReverseJournalAsync(Guid id, ReverseJournalEntryDto dto, CancellationToken ct = default);

    Task<JournalEntryDto?> GetJournalByIdAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<JournalEntryDto>> GetJournalsAsync(JournalFilterDto filter, CancellationToken ct = default);
}
