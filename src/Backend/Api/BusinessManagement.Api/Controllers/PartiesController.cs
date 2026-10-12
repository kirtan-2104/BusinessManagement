using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/parties")]
public class PartiesController : ApiController
{
    private readonly IPartyService _partyService;

    public PartiesController(IPartyService partyService)
    {
        _partyService = partyService;
    }

    [HttpGet]
    [HasPermission("PARTY_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PartyDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PartyDto>>>> GetParties(
        [FromQuery] string? search,
        [FromQuery] PartyType? partyType,
        [FromQuery] string? stateCode,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new PartyFilter(search, partyType, stateCode, isActive);
        var result = await _partyService.GetPagedAsync(filter, page, pageSize, cancellationToken);
        if (result.IsFailure)
            return PagedFailResponse<PartyDto>(result.Error.Code, result.Error.Message);

        return PagedResponse(result.Value!);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PARTY_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PartyDetailDto>>> GetParty(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _partyService.GetByIdAsync(id, cancellationToken);
        if (result.IsFailure)
            return FailResponse<PartyDetailDto>(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkResponse(result.Value!);
    }

    [HttpPost]
    [HasPermission("PARTY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<PartyDetailDto>>> CreateParty(
        [FromBody] CreatePartyRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _partyService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code == "PartyCodeExists" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return FailResponse<PartyDetailDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return CreatedAtAction(nameof(GetParty), new { id = result.Value!.Id }, ApiResponse<PartyDetailDto>.Ok(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("PARTY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PartyDetailDto>>> UpdateParty(
        Guid id,
        [FromBody] UpdatePartyRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _partyService.UpdateAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code.Contains("NOT_FOUND") ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
            return FailResponse<PartyDetailDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return OkResponse(result.Value!);
    }

    [HttpPut("{id:guid}/credit-terms")]
    [HasPermission("PARTY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<PartyDetailDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<PartyDetailDto>>> UpdateCreditTerms(
        Guid id,
        [FromBody] UpdateCreditTermsRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _partyService.UpdateCreditTermsAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code.Contains("NOT_FOUND") ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
            return FailResponse<PartyDetailDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return OkResponse(result.Value!);
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("PARTY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> ToggleStatus(
        Guid id,
        [FromQuery] bool active,
        CancellationToken cancellationToken = default)
    {
        var result = await _partyService.ToggleStatusAsync(id, active, cancellationToken);
        if (result.IsFailure)
            return FailResponse(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkEmptyResponse();
    }
}
