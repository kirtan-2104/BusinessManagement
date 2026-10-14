using BusinessManagement.Api.Authorization;
using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/customization/templates")]
public class DocumentTemplatesController : ControllerBase
{
    private readonly IDocumentTemplateService _templateService;

    public DocumentTemplatesController(IDocumentTemplateService templateService)
    {
        _templateService = templateService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<DocumentTemplateDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplates([FromQuery] string? documentType, CancellationToken cancellationToken)
    {
        var result = await _templateService.GetTemplatesAsync(documentType, cancellationToken);
        return Ok(ApiResponse<List<DocumentTemplateDto>>.SuccessResponse(result.Value!));
    }

    [HttpGet("default/{documentType}")]
    [ProducesResponseType(typeof(ApiResponse<DocumentTemplateDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaultTemplate(string documentType, CancellationToken cancellationToken)
    {
        var result = await _templateService.GetDefaultTemplateAsync(documentType, cancellationToken);
        return Ok(ApiResponse<DocumentTemplateDto>.SuccessResponse(result.Value!));
    }

    [HttpPost]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<DocumentTemplateDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTemplate([FromBody] CreateDocumentTemplateRequest request, CancellationToken cancellationToken)
    {
        var result = await _templateService.CreateTemplateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetDefaultTemplate), new { documentType = result.Value!.DocumentType }, ApiResponse<DocumentTemplateDto>.SuccessResponse(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<DocumentTemplateDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] UpdateDocumentTemplateRequest request, CancellationToken cancellationToken)
    {
        var result = await _templateService.UpdateTemplateAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<DocumentTemplateDto>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<DocumentTemplateDto>.SuccessResponse(result.Value!));
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("TENANCY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _templateService.DeleteTemplateAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(ApiResponse<bool>.FailureResponse(result.Error.Code, result.Error.Message));
        }

        return Ok(ApiResponse<bool>.SuccessResponse(true));
    }
}
