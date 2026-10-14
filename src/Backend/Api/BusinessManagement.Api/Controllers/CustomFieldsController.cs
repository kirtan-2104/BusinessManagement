using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/customization/fields")]
public class CustomFieldsController : ControllerBase
{
    private readonly ICustomFieldService _customFieldService;

    public CustomFieldsController(ICustomFieldService customFieldService)
    {
        _customFieldService = customFieldService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<CustomFieldDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefinitions([FromQuery] string? entityType, CancellationToken cancellationToken)
    {
        var result = await _customFieldService.GetDefinitionsAsync(entityType, cancellationToken);
        return Ok(ApiResponse<List<CustomFieldDefinitionDto>>.SuccessResponse(result.Value!));
    }

    [HttpPost]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<CustomFieldDefinitionDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateDefinition([FromBody] CreateCustomFieldRequest request, CancellationToken cancellationToken)
    {
        var result = await _customFieldService.CreateDefinitionAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<CustomFieldDefinitionDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return CreatedAtAction(nameof(GetDefinitions), new { entityType = result.Value!.EntityType }, ApiResponse<CustomFieldDefinitionDto>.SuccessResponse(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<CustomFieldDefinitionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateDefinition(Guid id, [FromBody] UpdateCustomFieldRequest request, CancellationToken cancellationToken)
    {
        var result = await _customFieldService.UpdateDefinitionAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<CustomFieldDefinitionDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<CustomFieldDefinitionDto>.SuccessResponse(result.Value!));
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteDefinition(Guid id, CancellationToken cancellationToken)
    {
        var result = await _customFieldService.DeleteDefinitionAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }

    [HttpGet("values/{entityId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<List<CustomFieldValueDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEntityValues(Guid entityId, CancellationToken cancellationToken)
    {
        var result = await _customFieldService.GetEntityValuesAsync(entityId, cancellationToken);
        return Ok(ApiResponse<List<CustomFieldValueDto>>.SuccessResponse(result.Value!));
    }

    [HttpPost("values/{entityId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetEntityValues(Guid entityId, [FromQuery] string entityType, [FromBody] List<SetCustomFieldValueRequest> values, CancellationToken cancellationToken)
    {
        var result = await _customFieldService.SetEntityValuesAsync(entityId, entityType, values, cancellationToken);
        return Ok(ApiResponse<bool>.SuccessResponse(result.Value));
    }
}
