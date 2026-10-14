using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/customization/labels")]
public class LabelsController : ControllerBase
{
    private readonly ILabelService _labelService;

    public LabelsController(ILabelService labelService)
    {
        _labelService = labelService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<LabelOverrideDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLabels([FromQuery] string? category, CancellationToken cancellationToken)
    {
        var result = await _labelService.GetLabelsAsync(category, cancellationToken);
        return Ok(ApiResponse<List<LabelOverrideDto>>.SuccessResponse(result.Value!));
    }

    [HttpGet("dictionary")]
    [ProducesResponseType(typeof(ApiResponse<LabelDictionaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLabelDictionary(CancellationToken cancellationToken)
    {
        var result = await _labelService.GetLabelDictionaryAsync(cancellationToken);
        return Ok(ApiResponse<LabelDictionaryDto>.SuccessResponse(result.Value!));
    }

    [HttpPost]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<LabelOverrideDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetLabel([FromBody] SetLabelOverrideRequest request, CancellationToken cancellationToken)
    {
        var result = await _labelService.SetLabelOverrideAsync(request, cancellationToken);
        return Ok(ApiResponse<LabelOverrideDto>.SuccessResponse(result.Value!));
    }

    [HttpDelete("{key}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetLabel(string key, CancellationToken cancellationToken)
    {
        var result = await _labelService.ResetLabelOverrideAsync(key, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }
}
