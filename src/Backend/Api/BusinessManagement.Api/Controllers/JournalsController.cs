using BusinessManagement.Api.Authorization;
using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/finance/journals")]
public class JournalsController : ApiController
{
    private readonly IJournalService _journalService;

    public JournalsController(IJournalService journalService)
    {
        _journalService = journalService;
    }

    [HttpGet]
    [HasPermission("JOURNAL_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<JournalEntryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<JournalEntryDto>>>> GetJournals(
        [FromQuery] JournalFilterDto filter,
        CancellationToken ct = default)
    {
        var result = await _journalService.GetJournalsAsync(filter, ct);
        return PagedResponse(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("JOURNAL_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> GetJournalById(Guid id, CancellationToken ct = default)
    {
        var journal = await _journalService.GetJournalByIdAsync(id, ct);
        if (journal == null)
            return FailResponse<JournalEntryDto>("NOT_FOUND", $"Journal entry '{id}' was not found.", StatusCodes.Status404NotFound);

        return OkResponse(journal);
    }

    [HttpPost("draft")]
    [HasPermission("JOURNAL_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> CreateDraft(
        [FromBody] CreateJournalEntryDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var created = await _journalService.CreateDraftJournalAsync(dto, ct);
            return CreatedResponse($"/api/v1/finance/journals/{created.Id}", created);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FailResponse<JournalEntryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost]
    [HasPermission("JOURNAL_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> CreateAndPost(
        [FromBody] CreateJournalEntryDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var created = await _journalService.CreateAndPostJournalAsync(dto, ct);
            return CreatedResponse($"/api/v1/finance/journals/{created.Id}", created);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FailResponse<JournalEntryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/post")]
    [HasPermission("JOURNAL_POST")]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> PostJournal(Guid id, CancellationToken ct = default)
    {
        try
        {
            var posted = await _journalService.PostJournalAsync(id, ct);
            return OkResponse(posted);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<JournalEntryDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<JournalEntryDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/reverse")]
    [HasPermission("JOURNAL_REVERSE")]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<JournalEntryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<JournalEntryDto>>> ReverseJournal(
        Guid id,
        [FromBody] ReverseJournalEntryDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var reversal = await _journalService.ReverseJournalAsync(id, dto, ct);
            return OkResponse(reversal);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<JournalEntryDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FailResponse<JournalEntryDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
