using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;
using BusinessManagement.Modules.Services.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class ServicesController : ApiController
{
    private readonly IProjectService _projectService;
    private readonly ITimesheetService _timesheetService;
    private readonly IServiceBillingService _billingService;

    public ServicesController(
        IProjectService projectService,
        ITimesheetService timesheetService,
        IServiceBillingService billingService)
    {
        _projectService = projectService;
        _timesheetService = timesheetService;
        _billingService = billingService;
    }

    // --- Projects ---
    [HttpGet("projects")]
    public async Task<ActionResult<ApiResponse<List<ProjectDto>>>> GetProjects(
        [FromQuery] ProjectType? type,
        [FromQuery] ProjectStatus? status,
        CancellationToken ct)
    {
        var projects = await _projectService.GetProjectsAsync(type, status, ct);
        return OkResponse(projects);
    }

    [HttpGet("projects/{id}")]
    public async Task<ActionResult<ApiResponse<ProjectDto?>>> GetProject(Guid id, CancellationToken ct)
    {
        var project = await _projectService.GetProjectByIdAsync(id, ct);
        return OkResponse(project);
    }

    [HttpPost("projects")]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> CreateProject([FromBody] CreateProjectRequest request, CancellationToken ct)
    {
        var project = await _projectService.CreateProjectAsync(request, ct);
        return CreatedResponse($"/api/v1/services/projects/{project.Id}", project);
    }

    [HttpPost("projects/{id}/milestones")]
    public async Task<ActionResult<ApiResponse<ProjectMilestoneDto>>> AddMilestone(Guid id, [FromBody] CreateMilestoneRequest request, CancellationToken ct)
    {
        var milestone = await _projectService.AddMilestoneAsync(id, request, ct);
        return OkResponse(milestone);
    }

    [HttpPost("projects/{id}/status")]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> UpdateStatus(Guid id, [FromQuery] ProjectStatus status, CancellationToken ct)
    {
        var project = await _projectService.UpdateProjectStatusAsync(id, status, ct);
        return OkResponse(project);
    }

    [HttpGet("projects/{id}/profitability")]
    public async Task<ActionResult<ApiResponse<ProjectProfitabilityDto>>> GetProfitability(Guid id, CancellationToken ct)
    {
        var report = await _projectService.GetProfitabilityAsync(id, ct);
        return OkResponse(report);
    }

    // --- Timesheets ---
    [HttpGet("timesheets")]
    public async Task<ActionResult<ApiResponse<List<TimesheetEntryDto>>>> GetTimesheets(
        [FromQuery] Guid? projectId,
        [FromQuery] Guid? userId,
        [FromQuery] TimesheetStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct)
    {
        var entries = await _timesheetService.GetTimesheetsAsync(projectId, userId, status, fromDate, toDate, ct);
        return OkResponse(entries);
    }

    [HttpPost("timesheets")]
    public async Task<ActionResult<ApiResponse<TimesheetEntryDto>>> LogTimesheet([FromBody] LogTimesheetRequest request, CancellationToken ct)
    {
        var entry = await _timesheetService.LogTimesheetAsync(request, ct);
        return CreatedResponse($"/api/v1/services/timesheets/{entry.Id}", entry);
    }

    [HttpPost("timesheets/{id}/submit")]
    public async Task<ActionResult<ApiResponse<TimesheetEntryDto>>> SubmitTimesheet(Guid id, CancellationToken ct)
    {
        var entry = await _timesheetService.SubmitTimesheetAsync(id, ct);
        return OkResponse(entry);
    }

    [HttpPost("timesheets/{id}/approve")]
    public async Task<ActionResult<ApiResponse<TimesheetEntryDto>>> ApproveTimesheet(Guid id, CancellationToken ct)
    {
        var entry = await _timesheetService.ApproveTimesheetAsync(id, ct);
        return OkResponse(entry);
    }

    [HttpPost("timesheets/{id}/reject")]
    public async Task<ActionResult<ApiResponse<TimesheetEntryDto>>> RejectTimesheet(Guid id, [FromBody] RejectTimesheetRequest request, CancellationToken ct)
    {
        var entry = await _timesheetService.RejectTimesheetAsync(id, request.Reason, ct);
        return OkResponse(entry);
    }

    // --- Service Contracts ---
    [HttpGet("contracts")]
    public async Task<ActionResult<ApiResponse<List<ServiceContractDto>>>> GetContracts(
        [FromQuery] Guid? clientId,
        [FromQuery] bool? activeOnly,
        CancellationToken ct)
    {
        var contracts = await _billingService.GetContractsAsync(clientId, activeOnly, ct);
        return OkResponse(contracts);
    }

    [HttpPost("contracts")]
    public async Task<ActionResult<ApiResponse<ServiceContractDto>>> CreateContract([FromBody] CreateServiceContractRequest request, CancellationToken ct)
    {
        var contract = await _billingService.CreateContractAsync(request, ct);
        return CreatedResponse($"/api/v1/services/contracts/{contract.Id}", contract);
    }

    // --- Expense Claims ---
    [HttpGet("expenses")]
    public async Task<ActionResult<ApiResponse<List<ProjectExpenseClaimDto>>>> GetExpenses(
        [FromQuery] Guid? projectId,
        [FromQuery] ExpenseClaimStatus? status,
        CancellationToken ct)
    {
        var expenses = await _billingService.GetExpenseClaimsAsync(projectId, status, ct);
        return OkResponse(expenses);
    }

    [HttpPost("expenses")]
    public async Task<ActionResult<ApiResponse<ProjectExpenseClaimDto>>> LogExpense([FromBody] CreateExpenseClaimRequest request, CancellationToken ct)
    {
        var expense = await _billingService.LogExpenseClaimAsync(request, ct);
        return CreatedResponse($"/api/v1/services/expenses/{expense.Id}", expense);
    }

    [HttpPost("expenses/{id}/submit")]
    public async Task<ActionResult<ApiResponse<ProjectExpenseClaimDto>>> SubmitExpense(Guid id, CancellationToken ct)
    {
        var expense = await _billingService.SubmitExpenseClaimAsync(id, ct);
        return OkResponse(expense);
    }

    [HttpPost("expenses/{id}/approve")]
    public async Task<ActionResult<ApiResponse<ProjectExpenseClaimDto>>> ApproveExpense(Guid id, CancellationToken ct)
    {
        var expense = await _billingService.ApproveExpenseClaimAsync(id, ct);
        return OkResponse(expense);
    }

    [HttpPost("expenses/{id}/reject")]
    public async Task<ActionResult<ApiResponse<ProjectExpenseClaimDto>>> RejectExpense(Guid id, [FromBody] RejectTimesheetRequest request, CancellationToken ct)
    {
        var expense = await _billingService.RejectExpenseClaimAsync(id, request.Reason, ct);
        return OkResponse(expense);
    }

    // --- Service Invoicing ---
    [HttpPost("projects/{id}/generate-invoice")]
    public async Task<ActionResult<ApiResponse<ServiceInvoiceResultDto>>> GenerateInvoice(Guid id, [FromBody] GenerateServiceInvoiceRequest request, CancellationToken ct)
    {
        var result = await _billingService.GenerateInvoiceAsync(id, request, ct);
        return OkResponse(result);
    }
}
