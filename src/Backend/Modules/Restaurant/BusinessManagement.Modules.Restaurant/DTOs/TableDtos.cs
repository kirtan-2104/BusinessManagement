using BusinessManagement.Modules.Restaurant.Entities;

namespace BusinessManagement.Modules.Restaurant.DTOs;

public record CreateTableRequest(
    string SectionName,
    string TableNumber,
    int SeatingCapacity,
    int PositionX = 0,
    int PositionY = 0,
    string? Notes = null
);

public record UpdateTableRequest(
    string SectionName,
    string TableNumber,
    int SeatingCapacity,
    string? Notes = null
);

public record UpdateTablePositionRequest(
    int PositionX,
    int PositionY
);

public record DiningTableDto(
    Guid Id,
    string SectionName,
    string TableNumber,
    int SeatingCapacity,
    TableStatus Status,
    Guid? CurrentOrderId,
    int PositionX,
    int PositionY,
    string? Notes
);
