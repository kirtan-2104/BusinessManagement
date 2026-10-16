using BusinessManagement.Modules.Payroll.DTOs;
using BusinessManagement.Modules.Payroll.Entities;
using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.Platform.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Payroll.Services;

public interface IAttendanceService
{
    Task<ApiResponse<bool>> MarkAttendanceAsync(MarkAttendanceRequest request);
    Task<ApiResponse<bool>> BulkMarkAttendanceAsync(BulkAttendanceRequest request);
    Task<ApiResponse<MonthlyAttendanceSummary>> FinalizeMonthlyAttendanceAsync(Guid employeeId, int year, int month);
    Task<ApiResponse<Guid>> ApplyLeaveAsync(LeaveApplicationRequest request);
    Task<ApiResponse<bool>> ApproveLeaveAsync(Guid leaveId);
    Task<ApiResponse<bool>> RejectLeaveAsync(Guid leaveId, string reason);
}

public class AttendanceService : IAttendanceService
{
    private readonly PayrollDbContext _db;
    private readonly ITenantContext _tenant;

    public AttendanceService(PayrollDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<ApiResponse<bool>> MarkAttendanceAsync(MarkAttendanceRequest request)
    {
        var existing = await _db.AttendanceRecords.FirstOrDefaultAsync(a =>
            a.TenantId == _tenant.TenantId &&
            a.EmployeeId == request.EmployeeId &&
            a.AttendanceDate.Date == request.AttendanceDate.Date);

        if (existing is not null)
        {
            existing.Status = request.Status;
            existing.CheckInTime = request.CheckInTime;
            existing.CheckOutTime = request.CheckOutTime;
            existing.Remarks = request.Remarks;
        }
        else
        {
            _db.AttendanceRecords.Add(new AttendanceRecord
            {
                TenantId = _tenant.TenantId,
                EmployeeId = request.EmployeeId,
                AttendanceDate = request.AttendanceDate.Date,
                Status = request.Status,
                CheckInTime = request.CheckInTime,
                CheckOutTime = request.CheckOutTime,
                Remarks = request.Remarks,
                Source = "Manual"
            });
        }

        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> BulkMarkAttendanceAsync(BulkAttendanceRequest request)
    {
        foreach (var r in request.Records)
            await MarkAttendanceAsync(r);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<MonthlyAttendanceSummary>> FinalizeMonthlyAttendanceAsync(
        Guid employeeId, int year, int month)
    {
        var records = await _db.AttendanceRecords
            .Where(a => a.EmployeeId == employeeId &&
                        a.AttendanceDate.Year == year &&
                        a.AttendanceDate.Month == month)
            .ToListAsync();

        var daysInMonth = DateTime.DaysInMonth(year, month);
        var summary = await _db.MonthlyAttendanceSummaries
            .FirstOrDefaultAsync(s =>
                s.TenantId == _tenant.TenantId &&
                s.EmployeeId == employeeId &&
                s.Year == year && s.Month == month)
            ?? new MonthlyAttendanceSummary
            {
                TenantId = _tenant.TenantId,
                EmployeeId = employeeId,
                Year = year,
                Month = month
            };

        summary.TotalCalendarDays = daysInMonth;
        summary.WorkingDays = records.Count(r =>
            r.Status != AttendanceStatus.WeeklyOff &&
            r.Status != AttendanceStatus.PublicHoliday);
        summary.PresentDays = records.Count(r => r.Status == AttendanceStatus.Present);
        summary.AbsentDays = records.Count(r => r.Status == AttendanceStatus.Absent);
        summary.HalfDays = records.Count(r => r.Status == AttendanceStatus.HalfDay);
        summary.LeaveDays = records.Count(r => r.Status == AttendanceStatus.Leave);
        summary.PublicHolidays = records.Count(r => r.Status == AttendanceStatus.PublicHoliday);
        summary.LateCount = records.Count(r => r.IsLate);
        summary.IsFinalized = true;
        summary.FinalizedBy = _tenant.CurrentUserId ?? "system";
        summary.FinalizedAt = DateTime.UtcNow;

        if (summary.Id == Guid.Empty)
            _db.MonthlyAttendanceSummaries.Add(summary);

        await _db.SaveChangesAsync();
        return ApiResponse<MonthlyAttendanceSummary>.Ok(summary);
    }

    public async Task<ApiResponse<Guid>> ApplyLeaveAsync(LeaveApplicationRequest request)
    {
        var leave = new LeaveApplication
        {
            TenantId = _tenant.TenantId,
            EmployeeId = request.EmployeeId,
            LeaveType = request.LeaveType,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            IsHalfDay = request.IsHalfDay,
            Reason = request.Reason,
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _tenant.CurrentUserId ?? "system"
        };
        _db.LeaveApplications.Add(leave);
        await _db.SaveChangesAsync();
        return ApiResponse<Guid>.Ok(leave.Id);
    }

    public async Task<ApiResponse<bool>> ApproveLeaveAsync(Guid leaveId)
    {
        var leave = await _db.LeaveApplications.FindAsync(leaveId);
        if (leave is null) return ApiResponse<bool>.Fail("Leave application not found.");
        if (leave.Status != LeaveStatus.Pending)
            return ApiResponse<bool>.Fail("Leave is not in Pending status.");
        leave.Status = LeaveStatus.Approved;
        leave.ApprovedBy = _tenant.CurrentUserId ?? "system";
        leave.ApprovedAt = DateTime.UtcNow;
        leave.UpdatedAt = DateTime.UtcNow;
        leave.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> RejectLeaveAsync(Guid leaveId, string reason)
    {
        var leave = await _db.LeaveApplications.FindAsync(leaveId);
        if (leave is null) return ApiResponse<bool>.Fail("Leave application not found.");
        if (leave.Status != LeaveStatus.Pending)
            return ApiResponse<bool>.Fail("Leave is not in Pending status.");
        leave.Status = LeaveStatus.Rejected;
        leave.RejectionReason = reason;
        leave.UpdatedAt = DateTime.UtcNow;
        leave.UpdatedBy = _tenant.CurrentUserId ?? "system";
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }
}
