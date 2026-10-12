using BusinessManagement.Platform.Tenancy.DTOs;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Tenancy.Services;

public interface ILocationService
{
    Task<Result<List<BranchDto>>> GetBranchesAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<Result<BranchDto>> GetBranchByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<BranchDto>> CreateBranchAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<BranchDto>> UpdateBranchAsync(
        Guid id,
        UpdateBranchRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ToggleBranchStatusAsync(
        Guid id,
        bool activate,
        CancellationToken cancellationToken = default);

    Task<Result<List<WarehouseDto>>> GetWarehousesAsync(
        Guid? branchId = null,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<Result<WarehouseDto>> GetWarehouseByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<WarehouseDto>> CreateWarehouseAsync(
        CreateWarehouseRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<WarehouseDto>> UpdateWarehouseAsync(
        Guid id,
        UpdateWarehouseRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> ToggleWarehouseStatusAsync(
        Guid id,
        bool activate,
        CancellationToken cancellationToken = default);
}
