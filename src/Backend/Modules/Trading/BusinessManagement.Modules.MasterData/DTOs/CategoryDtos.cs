namespace BusinessManagement.Modules.MasterData.DTOs;

public record CategoryDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    string? ParentName,
    bool IsActive,
    int SubCategoryCount,
    int ProductCount);

public record CategoryTreeDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    bool IsActive,
    List<CategoryTreeDto> Children);

public record CreateCategoryRequest(
    string Code,
    string Name,
    Guid? ParentId = null);

public record UpdateCategoryRequest(
    string Name,
    Guid? ParentId = null);
