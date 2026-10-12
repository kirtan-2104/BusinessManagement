using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/categories")]
public class CategoriesController : ApiController
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet("tree")]
    [HasPermission("PRODUCT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryTreeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<CategoryTreeDto>>>> GetTree(
        CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.GetTreeAsync(cancellationToken);
        if (result.IsFailure)
            return FailResponse<List<CategoryTreeDto>>(result.Error.Code, result.Error.Message);

        return OkResponse(result.Value!);
    }

    [HttpGet]
    [HasPermission("PRODUCT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> GetCategories(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.GetPagedAsync(page, pageSize, cancellationToken);
        if (result.IsFailure)
            return PagedFailResponse<CategoryDto>(result.Error.Code, result.Error.Message);

        return PagedResponse(result.Value!);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PRODUCT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> GetCategory(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.GetByIdAsync(id, cancellationToken);
        if (result.IsFailure)
            return FailResponse<CategoryDto>(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkResponse(result.Value!);
    }

    [HttpPost]
    [HasPermission("CATEGORY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> CreateCategory(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code == "CategoryCodeExists" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return FailResponse<CategoryDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return CreatedAtAction(nameof(GetCategory), new { id = result.Value!.Id }, ApiResponse<CategoryDto>.Ok(result.Value!));
    }

    [HttpPut("{id:guid}")]
    [HasPermission("CATEGORY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> UpdateCategory(
        Guid id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.UpdateAsync(id, request, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error.Code.Contains("NOT_FOUND") ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest;
            return FailResponse<CategoryDto>(result.Error.Code, result.Error.Message, statusCode);
        }

        return OkResponse(result.Value!);
    }

    [HttpPatch("{id:guid}/status")]
    [HasPermission("CATEGORY_MANAGE")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> ToggleStatus(
        Guid id,
        [FromQuery] bool active,
        CancellationToken cancellationToken = default)
    {
        var result = await _categoryService.ToggleStatusAsync(id, active, cancellationToken);
        if (result.IsFailure)
            return FailResponse(result.Error.Code, result.Error.Message, StatusCodes.Status404NotFound);

        return OkEmptyResponse();
    }
}
