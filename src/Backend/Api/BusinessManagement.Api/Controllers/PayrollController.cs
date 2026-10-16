using BusinessManagement.Modules.Payroll.DTOs;
using BusinessManagement.Modules.Payroll.Entities;
using BusinessManagement.Modules.Payroll.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class PayrollController : ApiController
{
    private readonly IEmployeeService _employeeService;
    private readonly ISalaryStructureService _salaryService;
    private readonly IAttendanceService _attendanceService;
    private readonly IPayrollRunService _payrollRunService;
    private readonly IStatutoryComplianceService _statutoryService;

    public PayrollController(
        IEmployeeService employeeService,
        ISalaryStructureService salaryService,
        IAttendanceService attendanceService,
        IPayrollRunService payrollRunService,
        IStatutoryComplianceService statutoryService)
    {
        _employeeService = employeeService;
        _salaryService = salaryService;
        _attendanceService = attendanceService;
        _payrollRunService = payrollRunService;
        _statutoryService = statutoryService;
    }

    // ─── Employees ────────────────────────────────────────────────────────────

    [HttpGet("employees")]
    public async Task<ActionResult<ApiResponse<IEnumerable<EmployeeDto>>>> ListEmployees(
        [FromQuery] EmploymentStatus? status,
        [FromQuery] string? department)
    {
        var result = await _employeeService.ListEmployeesAsync(status, department);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("employees/{id}")]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> GetEmployee(Guid id)
    {
        var result = await _employeeService.GetEmployeeAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("employees")]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> CreateEmployee([FromBody] CreateEmployeeRequest request)
    {
        var result = await _employeeService.CreateEmployeeAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("employees/{id}")]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> UpdateEmployee(Guid id, [FromBody] UpdateEmployeeRequest request)
    {
        var result = await _employeeService.UpdateEmployeeAsync(id, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("employees/{id}/terminate")]
    public async Task<ActionResult<ApiResponse<bool>>> TerminateEmployee(
        Guid id,
        [FromQuery] DateTime lastWorkingDate,
        [FromQuery] string reason)
    {
        var result = await _employeeService.TerminateEmployeeAsync(id, lastWorkingDate, reason);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Salary Structures ────────────────────────────────────────────────────

    [HttpPost("salary-structures")]
    public async Task<ActionResult<ApiResponse<Guid>>> CreateSalaryStructure([FromBody] CreateSalaryStructureRequest request)
    {
        var result = await _salaryService.CreateSalaryStructureAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("salary-structures/assign")]
    public async Task<ActionResult<ApiResponse<bool>>> AssignSalaryStructure([FromBody] AssignSalaryRequest request)
    {
        var result = await _salaryService.AssignSalaryStructureAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Attendance ───────────────────────────────────────────────────────────

    [HttpPost("attendance")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkAttendance([FromBody] MarkAttendanceRequest request)
    {
        var result = await _attendanceService.MarkAttendanceAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("attendance/bulk")]
    public async Task<ActionResult<ApiResponse<bool>>> BulkMarkAttendance([FromBody] BulkAttendanceRequest request)
    {
        var result = await _attendanceService.BulkMarkAttendanceAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("attendance/finalize")]
    public async Task<ActionResult<ApiResponse<MonthlyAttendanceSummary>>> FinalizeMonthlyAttendance(
        [FromQuery] Guid employeeId,
        [FromQuery] int year,
        [FromQuery] int month)
    {
        var result = await _attendanceService.FinalizeMonthlyAttendanceAsync(employeeId, year, month);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Leave ────────────────────────────────────────────────────────────────

    [HttpPost("leave-applications")]
    public async Task<ActionResult<ApiResponse<Guid>>> ApplyLeave([FromBody] LeaveApplicationRequest request)
    {
        var result = await _attendanceService.ApplyLeaveAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("leave-applications/{id}/approve")]
    public async Task<ActionResult<ApiResponse<bool>>> ApproveLeave(Guid id)
    {
        var result = await _attendanceService.ApproveLeaveAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("leave-applications/{id}/reject")]
    public async Task<ActionResult<ApiResponse<bool>>> RejectLeave(Guid id, [FromBody] RejectLeaveRequest request)
    {
        var result = await _attendanceService.RejectLeaveAsync(id, request.RejectionReason);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Payroll Runs ─────────────────────────────────────────────────────────

    [HttpGet("payroll-runs")]
    public async Task<ActionResult<ApiResponse<IEnumerable<PayrollRunSummaryDto>>>> ListPayrollRuns(
        [FromQuery] int? year)
    {
        var result = await _payrollRunService.ListPayrollRunsAsync(year);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("payroll-runs/{id}")]
    public async Task<ActionResult<ApiResponse<PayrollRunSummaryDto>>> GetPayrollRun(Guid id)
    {
        var result = await _payrollRunService.GetPayrollRunAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("payroll-runs")]
    public async Task<ActionResult<ApiResponse<PayrollRunSummaryDto>>> InitiatePayrollRun([FromBody] InitiatePayrollRunRequest request)
    {
        var result = await _payrollRunService.InitiatePayrollRunAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("payroll-runs/{id}/approve")]
    public async Task<ActionResult<ApiResponse<bool>>> ApprovePayrollRun(Guid id)
    {
        var result = await _payrollRunService.ApprovePayrollRunAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("payroll-runs/{id}/mark-paid")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkPayrollPaid(Guid id)
    {
        var result = await _payrollRunService.MarkPayrollPaidAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("payroll-runs/{id}/reverse")]
    public async Task<ActionResult<ApiResponse<bool>>> ReversePayrollRun(Guid id, [FromQuery] string reason)
    {
        var result = await _payrollRunService.ReversePayrollRunAsync(id, reason);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── Payslips ─────────────────────────────────────────────────────────────

    [HttpGet("payroll-runs/{runId}/payslips")]
    public async Task<ActionResult<ApiResponse<IEnumerable<PayslipDto>>>> GetPayslips(Guid runId)
    {
        var result = await _payrollRunService.GetPayslipsForRunAsync(runId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("payslips/{id}")]
    public async Task<ActionResult<ApiResponse<PayslipDto>>> GetPayslip(Guid id)
    {
        var result = await _payrollRunService.GetPayslipAsync(id);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ─── TDS / Statutory ─────────────────────────────────────────────────────

    [HttpPost("tds-projections")]
    public async Task<ActionResult<ApiResponse<Guid>>> CreateTdsProjection([FromBody] TdsProjectionRequest request)
    {
        var result = await _statutoryService.CreateTdsProjectionAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("tds-projections")]
    public async Task<ActionResult<ApiResponse<TdsProjection>>> GetTdsProjection(
        [FromQuery] Guid employeeId,
        [FromQuery] int financialYear)
    {
        var result = await _statutoryService.GetTdsProjectionAsync(employeeId, financialYear);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("statutory-returns")]
    public async Task<ActionResult<ApiResponse<Guid>>> CreateStatutoryReturn([FromBody] StatutoryReturnRequest request)
    {
        var result = await _statutoryService.CreateStatutoryReturnAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("statutory-returns/{id}/file")]
    public async Task<ActionResult<ApiResponse<bool>>> FileStatutoryReturn(Guid id, [FromBody] FileStatutoryReturnRequest request)
    {
        var result = await _statutoryService.FileStatutoryReturnAsync(id, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("statutory-returns/pending")]
    public async Task<ActionResult<ApiResponse<IEnumerable<StatutoryReturn>>>> GetPendingReturns()
    {
        var result = await _statutoryService.GetPendingStatutoryReturnsAsync();
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
