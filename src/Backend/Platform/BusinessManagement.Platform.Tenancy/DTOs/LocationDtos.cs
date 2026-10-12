namespace BusinessManagement.Platform.Tenancy.DTOs;

public record BranchDto(
    Guid Id,
    string Code,
    string Name,
    string? GstNumber,
    string? AddressLine1,
    string? City,
    string? State,
    string? StateCode,
    string? PostalCode,
    string Country,
    string? Phone,
    bool IsActive,
    int WarehouseCount);

public record WarehouseDto(
    Guid Id,
    Guid BranchId,
    string BranchName,
    string Code,
    string Name,
    string? Address,
    bool IsActive);

public record CreateBranchRequest(
    string Code,
    string Name,
    string? GstNumber = null,
    string? AddressLine1 = null,
    string? City = null,
    string? State = null,
    string? StateCode = null,
    string? PostalCode = null,
    string Country = "IND",
    string? Phone = null);

public record UpdateBranchRequest(
    string Name,
    string? GstNumber = null,
    string? AddressLine1 = null,
    string? City = null,
    string? State = null,
    string? StateCode = null,
    string? PostalCode = null,
    string Country = "IND",
    string? Phone = null);

public record CreateWarehouseRequest(
    Guid BranchId,
    string Code,
    string Name,
    string? Address = null);

public record UpdateWarehouseRequest(
    string Name,
    string? Address = null);
