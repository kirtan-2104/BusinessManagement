namespace BusinessManagement.SharedKernel.Application;

/// <summary>
/// Standard API response envelope as defined in ARCHITECTURE.md Section 6.
/// All API endpoints return responses in this envelope.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public IReadOnlyList<ApiError> Errors { get; init; } = Array.Empty<ApiError>();
    public PaginationMeta? Meta { get; init; }

    public static ApiResponse<T> Ok(T data, PaginationMeta? meta = null) => new()
    {
        Success = true,
        Data = data,
        Errors = Array.Empty<ApiError>(),
        Meta = meta
    };

    public static ApiResponse<T> SuccessResponse(T data, PaginationMeta? meta = null) => Ok(data, meta);

    public static ApiResponse<T> Fail(string message) => Fail("ERROR", message);

    public static ApiResponse<T> Fail(string code, string message, string? field = null) => new()
    {
        Success = false,
        Data = default,
        Errors = new[] { new ApiError(code, message, field) },
        Meta = null
    };

    public static ApiResponse<T> FailureResponse(string code, string message, string? field = null) => Fail(code, message, field);

    public static ApiResponse<T> Fail(IEnumerable<ApiError> errors) => new()
    {
        Success = false,
        Data = default,
        Errors = errors.ToArray(),
        Meta = null
    };

    public static ApiResponse<T> FailureResponse(IEnumerable<ApiError> errors) => Fail(errors);
}

public class ApiResponse
{
    public bool Success { get; init; }
    public object? Data { get; init; }
    public IReadOnlyList<ApiError> Errors { get; init; } = Array.Empty<ApiError>();
    public PaginationMeta? Meta { get; init; }

    public static ApiResponse Ok(object? data = null) => new()
    {
        Success = true,
        Data = data,
        Errors = Array.Empty<ApiError>()
    };

    public static ApiResponse SuccessResponse(object? data = null) => Ok(data);

    public static ApiResponse Fail(string message) => Fail("ERROR", message);

    public static ApiResponse Fail(string code, string message, string? field = null) => new()
    {
        Success = false,
        Data = null,
        Errors = new[] { new ApiError(code, message, field) }
    };

    public static ApiResponse FailureResponse(string code, string message, string? field = null) => Fail(code, message, field);

    public static ApiResponse Fail(IEnumerable<ApiError> errors) => new()
    {
        Success = false,
        Data = null,
        Errors = errors.ToArray()
    };

    public static ApiResponse FailureResponse(IEnumerable<ApiError> errors) => Fail(errors);
}

public record ApiError(string Code, string Message, string? Field = null);

public record PaginationMeta(int Page, int PageSize, int TotalCount, int TotalPages)
{
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
