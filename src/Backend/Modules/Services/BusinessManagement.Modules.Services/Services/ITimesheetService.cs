using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;

namespace BusinessManagement.Modules.Services.Services;

public interface ITimesheetService
{
    Task<List<TimesheetEntryDto>> GetTimesheetsAsync(
        Guid? projectId = null,
        Guid? userId = null,
        TimesheetStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);

    Task<TimesheetEntryDto?> GetTimesheetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TimesheetEntryDto> LogTimesheetAsync(LogTimesheetRequest request, CancellationToken cancellationToken = default);
    Task<TimesheetEntryDto> SubmitTimesheetAsync(Guid timesheetId, CancellationToken cancellationToken = default);
    Task<TimesheetEntryDto> ApproveTimesheetAsync(Guid timesheetId, CancellationToken cancellationToken = default);
    Task<TimesheetEntryDto> RejectTimesheetAsync(Guid timesheetId, string reason, CancellationToken cancellationToken = default);
}
