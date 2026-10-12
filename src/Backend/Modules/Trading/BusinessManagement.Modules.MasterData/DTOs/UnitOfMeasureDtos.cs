namespace BusinessManagement.Modules.MasterData.DTOs;

public record UnitOfMeasureDto(
    Guid Id,
    string Code,
    string Name,
    string Symbol,
    bool IsBaseUnit,
    bool IsActive);

public record CreateUnitRequest(
    string Code,
    string Name,
    string Symbol,
    bool IsBaseUnit = false);

public record UpdateUnitRequest(
    string Name,
    string Symbol,
    bool IsBaseUnit = false);
