using BusinessManagement.Modules.Services.DTOs;
using BusinessManagement.Modules.Services.Entities;
using BusinessManagement.Modules.Services.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Services.Services;

public class ServiceBillingService : IServiceBillingService
{
    private readonly ServicesDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public ServiceBillingService(
        ServicesDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<ServiceContractDto>> GetContractsAsync(Guid? clientId = null, bool? activeOnly = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ServiceContracts.AsNoTracking();

        if (clientId.HasValue)
            query = query.Where(c => c.ClientId == clientId.Value);

        if (activeOnly.HasValue)
            query = query.Where(c => c.IsActive == activeOnly.Value);

        var contracts = await query.OrderByDescending(c => c.StartDate).ToListAsync(cancellationToken);
        return contracts.Select(c => new ServiceContractDto(
            c.Id,
            c.ContractNumber,
            c.ClientId,
            c.ClientName,
            c.ProjectId,
            c.Title,
            c.StartDate,
            c.EndDate,
            c.RetainerAmount,
            c.BillingCycle,
            c.IsActive,
            c.TermsAndConditions
        )).ToList();
    }

    public async Task<ServiceContractDto> CreateContractAsync(CreateServiceContractRequest request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.ServiceContracts
            .AnyAsync(c => c.ContractNumber == request.ContractNumber.Trim().ToUpperInvariant(), cancellationToken);

        if (exists)
            throw new InvalidOperationException($"Contract with number '{request.ContractNumber}' already exists.");

        var contract = new ServiceContract(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.ContractNumber,
            request.ClientId,
            request.ClientName,
            request.Title,
            request.StartDate,
            request.EndDate,
            request.RetainerAmount,
            request.BillingCycle,
            request.ProjectId,
            request.TermsAndConditions);

        _dbContext.ServiceContracts.Add(contract);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ServiceContractDto(
            contract.Id,
            contract.ContractNumber,
            contract.ClientId,
            contract.ClientName,
            contract.ProjectId,
            contract.Title,
            contract.StartDate,
            contract.EndDate,
            contract.RetainerAmount,
            contract.BillingCycle,
            contract.IsActive,
            contract.TermsAndConditions);
    }

    public async Task<List<ProjectExpenseClaimDto>> GetExpenseClaimsAsync(Guid? projectId = null, ExpenseClaimStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ProjectExpenseClaims
            .Include(e => e.Project)
            .AsNoTracking();

        if (projectId.HasValue)
            query = query.Where(e => e.ProjectId == projectId.Value);

        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);

        var claims = await query.OrderByDescending(e => e.ExpenseDate).ToListAsync(cancellationToken);
        return claims.Select(MapToExpenseDto).ToList();
    }

    public async Task<ProjectExpenseClaimDto> LogExpenseClaimAsync(CreateExpenseClaimRequest request, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects.FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);
        if (project == null)
            throw new KeyNotFoundException($"Project {request.ProjectId} not found.");

        var userId = _currentUserContext.UserId ?? Guid.NewGuid();
        var userName = !string.IsNullOrWhiteSpace(_currentUserContext.FullName) ? _currentUserContext.FullName : "Consultant";

        var claim = new ProjectExpenseClaim(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.ProjectId,
            userId,
            userName,
            request.ExpenseDate,
            request.Category,
            request.Amount,
            request.Currency,
            request.IsClientBillable,
            request.MarkupPercent,
            request.Description,
            request.ReceiptAttachmentUrl);

        _dbContext.ProjectExpenseClaims.Add(claim);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToExpenseDto(claim, project.ProjectCode, project.Name);
    }

    public async Task<ProjectExpenseClaimDto> SubmitExpenseClaimAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.ProjectExpenseClaims.Include(e => e.Project).FirstOrDefaultAsync(e => e.Id == claimId, cancellationToken);
        if (claim == null)
            throw new KeyNotFoundException($"Expense claim {claimId} not found.");

        claim.Submit();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToExpenseDto(claim);
    }

    public async Task<ProjectExpenseClaimDto> ApproveExpenseClaimAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.ProjectExpenseClaims.Include(e => e.Project).FirstOrDefaultAsync(e => e.Id == claimId, cancellationToken);
        if (claim == null)
            throw new KeyNotFoundException($"Expense claim {claimId} not found.");

        var approverId = _currentUserContext.UserId ?? Guid.NewGuid();
        claim.Approve(approverId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToExpenseDto(claim);
    }

    public async Task<ProjectExpenseClaimDto> RejectExpenseClaimAsync(Guid claimId, string reason, CancellationToken cancellationToken = default)
    {
        var claim = await _dbContext.ProjectExpenseClaims.Include(e => e.Project).FirstOrDefaultAsync(e => e.Id == claimId, cancellationToken);
        if (claim == null)
            throw new KeyNotFoundException($"Expense claim {claimId} not found.");

        claim.Reject(reason);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToExpenseDto(claim);
    }

    public async Task<ServiceInvoiceResultDto> GenerateInvoiceAsync(Guid projectId, GenerateServiceInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .Include(p => p.Milestones)
            .Include(p => p.Timesheets)
            .Include(p => p.Expenses)
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project == null)
            throw new KeyNotFoundException($"Project {projectId} not found.");

        var invoiceId = Guid.NewGuid();
        var invoiceReferenceCode = $"INV-SRV-{DateTime.UtcNow:yyyyMMdd}-{Math.Floor(1000 + new Random().NextDouble() * 9000)}";

        // Bill Timesheets
        var timesheetsToBill = project.Timesheets
            .Where(t => t.Status == TimesheetStatus.Approved && t.IsBillable)
            .Where(t => request.TimesheetIds == null || request.TimesheetIds.Contains(t.Id))
            .ToList();

        foreach (var t in timesheetsToBill)
        {
            t.MarkBilled(invoiceId);
        }

        // Bill Milestones
        var milestonesToBill = project.Milestones
            .Where(m => m.Status == MilestoneStatus.Completed)
            .Where(m => request.MilestoneIds == null || request.MilestoneIds.Contains(m.Id))
            .ToList();

        foreach (var m in milestonesToBill)
        {
            m.MarkBilled(invoiceId);
        }

        // Bill Expenses
        var expensesToBill = project.Expenses
            .Where(e => e.Status == ExpenseClaimStatus.Approved && e.IsClientBillable)
            .Where(e => request.ExpenseClaimIds == null || request.ExpenseClaimIds.Contains(e.Id))
            .ToList();

        foreach (var e in expensesToBill)
        {
            e.MarkBilled(invoiceId);
        }

        var totalLabor = timesheetsToBill.Sum(t => t.TotalBillingAmount);
        var totalMilestones = milestonesToBill.Sum(m => m.MilestoneAmount);
        var totalExpenses = expensesToBill.Sum(e => e.BilledAmount);
        var totalInvoiceAmount = totalLabor + totalMilestones + totalExpenses;

        if (totalInvoiceAmount <= 0)
        {
            throw new InvalidOperationException("No billable items (approved timesheets, completed milestones, or approved expenses) were selected or available for invoicing.");
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ServiceInvoiceResultDto(
            project.Id,
            project.ProjectCode,
            project.ClientName,
            timesheetsToBill.Count,
            milestonesToBill.Count,
            expensesToBill.Count,
            totalLabor,
            totalMilestones,
            totalExpenses,
            totalInvoiceAmount,
            invoiceReferenceCode);
    }

    private static ProjectExpenseClaimDto MapToExpenseDto(ProjectExpenseClaim e)
    {
        return MapToExpenseDto(e, e.Project?.ProjectCode ?? "N/A", e.Project?.Name ?? "N/A");
    }

    private static ProjectExpenseClaimDto MapToExpenseDto(ProjectExpenseClaim e, string projectCode, string projectName)
    {
        return new ProjectExpenseClaimDto(
            e.Id,
            e.ProjectId,
            projectCode,
            projectName,
            e.UserId,
            e.UserName,
            e.ExpenseDate,
            e.Category,
            e.Amount,
            e.Currency,
            e.IsClientBillable,
            e.MarkupPercent,
            e.BilledAmount,
            e.Description,
            e.ReceiptAttachmentUrl,
            e.Status,
            e.ApprovedByUserId,
            e.ApprovedAt,
            e.RejectionReason,
            e.SalesInvoiceId);
    }
}
