using BusinessManagement.Api.Middleware;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

/// <summary>
/// Base API controller providing standardized response helper methods.
/// All module API controllers inherit from this base class.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public abstract class ApiController : ControllerBase
{
    protected string CorrelationId =>
        HttpContext.Items[CorrelationIdMiddleware.CorrelationIdHeader]?.ToString() ?? Guid.NewGuid().ToString("N");

    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, PaginationMeta? meta = null) =>
        Ok(ApiResponse<T>.Ok(data, meta));

    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(string uri, T data) =>
        Created(uri, ApiResponse<T>.Ok(data));

    protected ActionResult<ApiResponse<IReadOnlyList<T>>> PagedResponse<T>(PagedResult<T> pagedResult) =>
        Ok(ApiResponse<IReadOnlyList<T>>.Ok(pagedResult.Items, pagedResult.ToMeta()));

    protected ActionResult<ApiResponse> OkEmptyResponse() =>
        Ok(ApiResponse.Ok());

    protected ActionResult<ApiResponse> FailResponse(string code, string message, int statusCode = 400) =>
        StatusCode(statusCode, ApiResponse.Fail(code, message));

    protected ActionResult<ApiResponse<T>> FailResponse<T>(string code, string message, int statusCode = 400) =>
        StatusCode(statusCode, ApiResponse<T>.Fail(code, message));

    protected ActionResult<ApiResponse<IReadOnlyList<T>>> PagedFailResponse<T>(string code, string message, int statusCode = 400) =>
        StatusCode(statusCode, ApiResponse<IReadOnlyList<T>>.Fail(code, message));
}
