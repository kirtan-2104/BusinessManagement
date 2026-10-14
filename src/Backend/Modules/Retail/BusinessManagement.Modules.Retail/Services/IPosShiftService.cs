using BusinessManagement.Modules.Retail.DTOs;

namespace BusinessManagement.Modules.Retail.Services;

public interface IPosShiftService
{
    Task<PosShiftDto> OpenShiftAsync(OpenShiftRequest request, CancellationToken cancellationToken = default);
    Task<PosShiftDto> CloseShiftAsync(CloseShiftRequest request, CancellationToken cancellationToken = default);
    Task<PosShiftDto?> GetActiveShiftForRegisterAsync(Guid registerId, CancellationToken cancellationToken = default);
    Task<PosShiftDto?> GetActiveShiftForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<PosZReportDto> GetZReportAsync(Guid shiftId, CancellationToken cancellationToken = default);
    Task<List<PosShiftDto>> GetRecentShiftsAsync(Guid? registerId = null, int limit = 20, CancellationToken cancellationToken = default);
    Task<List<PosRegisterDto>> GetRegistersAsync(Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<PosRegisterDto> CreateRegisterAsync(CreatePosRegisterRequest request, CancellationToken cancellationToken = default);
}
