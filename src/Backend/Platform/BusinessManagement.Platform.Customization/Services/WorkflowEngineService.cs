using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Entities;
using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Customization.Services;

public interface IWorkflowEngineService
{
    Task<Result<List<ApprovalRuleDto>>> GetRulesAsync(string? entityType = null, CancellationToken cancellationToken = default);
    Task<Result<ApprovalRuleDto>> CreateRuleAsync(CreateApprovalRuleRequest request, CancellationToken cancellationToken = default);
    Task<Result<ApprovalRuleDto>> UpdateRuleAsync(Guid id, UpdateApprovalRuleRequest request, CancellationToken cancellationToken = default);
    Task<Result<bool>> DeleteRuleAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<EvaluateWorkflowResult>> EvaluateTransactionAsync(
        string entityType,
        Guid entityId,
        decimal amount,
        decimal? discountPercent = null,
        decimal? creditLimit = null,
        decimal? currentBalance = null,
        string requestedBy = "SYSTEM",
        CancellationToken cancellationToken = default);

    Task<Result<List<ApprovalRequestDto>>> GetPendingApprovalsAsync(string? entityType = null, CancellationToken cancellationToken = default);
    Task<Result<ApprovalRequestDto>> GetApprovalRequestAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ApprovalRequestDto>> ReviewApprovalAsync(Guid id, ReviewApprovalRequest request, string reviewerName, CancellationToken cancellationToken = default);
}

public class WorkflowEngineService : IWorkflowEngineService
{
    private readonly CustomizationDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public WorkflowEngineService(CustomizationDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<ApprovalRuleDto>>> GetRulesAsync(string? entityType = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ApprovalRules.AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(r => r.EntityType == entityType.Trim());
        }

        var list = await query
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.RuleName)
            .Select(r => new ApprovalRuleDto(
                r.Id,
                r.EntityType,
                r.RuleName,
                r.TriggerCondition,
                r.ThresholdValue,
                r.RequiredApproverRole,
                r.Priority,
                r.IsActive))
            .ToListAsync(cancellationToken);

        return Result<List<ApprovalRuleDto>>.Success(list);
    }

    public async Task<Result<ApprovalRuleDto>> CreateRuleAsync(CreateApprovalRuleRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;

        var rule = new ApprovalRule(
            Guid.NewGuid(),
            tenantId,
            request.EntityType,
            request.RuleName,
            request.TriggerCondition,
            request.ThresholdValue,
            request.RequiredApproverRole,
            request.Priority);

        await _dbContext.ApprovalRules.AddAsync(rule, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new ApprovalRuleDto(
            rule.Id,
            rule.EntityType,
            rule.RuleName,
            rule.TriggerCondition,
            rule.ThresholdValue,
            rule.RequiredApproverRole,
            rule.Priority,
            rule.IsActive);

        return Result<ApprovalRuleDto>.Success(dto);
    }

    public async Task<Result<ApprovalRuleDto>> UpdateRuleAsync(Guid id, UpdateApprovalRuleRequest request, CancellationToken cancellationToken = default)
    {
        var rule = await _dbContext.ApprovalRules.FindAsync(new object[] { id }, cancellationToken);
        if (rule == null)
        {
            return Result<ApprovalRuleDto>.Failure(Error.NotFound("ApprovalRule", id));
        }

        rule.Update(
            request.RuleName,
            request.TriggerCondition,
            request.ThresholdValue,
            request.RequiredApproverRole,
            request.Priority,
            request.IsActive);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new ApprovalRuleDto(
            rule.Id,
            rule.EntityType,
            rule.RuleName,
            rule.TriggerCondition,
            rule.ThresholdValue,
            rule.RequiredApproverRole,
            rule.Priority,
            rule.IsActive);

        return Result<ApprovalRuleDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteRuleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _dbContext.ApprovalRules.FindAsync(new object[] { id }, cancellationToken);
        if (rule == null)
        {
            return Result<bool>.Failure(Error.NotFound("ApprovalRule", id));
        }

        _dbContext.ApprovalRules.Remove(rule);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Evaluates transaction against active approval rules without arbitrary code execution (Rule 19 compliant).
    /// </summary>
    public async Task<Result<EvaluateWorkflowResult>> EvaluateTransactionAsync(
        string entityType,
        Guid entityId,
        decimal amount,
        decimal? discountPercent = null,
        decimal? creditLimit = null,
        decimal? currentBalance = null,
        string requestedBy = "SYSTEM",
        CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var normalizedType = entityType.Trim();

        var activeRules = await _dbContext.ApprovalRules
            .Where(r => r.EntityType == normalizedType && r.IsActive)
            .OrderBy(r => r.Priority)
            .ToListAsync(cancellationToken);

        foreach (var rule in activeRules)
        {
            bool isTriggered = false;
            decimal triggerVal = 0;
            string reason = string.Empty;

            switch (rule.TriggerCondition)
            {
                case WorkflowTriggerCondition.AmountGreaterThan:
                    if (amount > rule.ThresholdValue)
                    {
                        isTriggered = true;
                        triggerVal = amount;
                        reason = $"Transaction amount ({amount:N2}) exceeds threshold ({rule.ThresholdValue:N2})";
                    }
                    break;

                case WorkflowTriggerCondition.DiscountPercentGreaterThan:
                    if (discountPercent.HasValue && discountPercent.Value > rule.ThresholdValue)
                    {
                        isTriggered = true;
                        triggerVal = discountPercent.Value;
                        reason = $"Discount percentage ({discountPercent.Value:N2}%) exceeds threshold ({rule.ThresholdValue:N2}%)";
                    }
                    break;

                case WorkflowTriggerCondition.CreditLimitExceeded:
                    if (creditLimit.HasValue && currentBalance.HasValue && (currentBalance.Value + amount) > creditLimit.Value)
                    {
                        isTriggered = true;
                        triggerVal = (currentBalance.Value + amount) - creditLimit.Value;
                        reason = $"Exposure ({currentBalance.Value + amount:N2}) exceeds customer credit limit ({creditLimit.Value:N2}) by {triggerVal:N2}";
                    }
                    break;
            }

            if (isTriggered)
            {
                // Check if there is already an existing approved or pending request
                var existing = await _dbContext.ApprovalRequests
                    .Where(a => a.EntityId == entityId && a.RuleId == rule.Id)
                    .OrderByDescending(a => a.RequestedAt)
                    .FirstOrDefaultAsync(cancellationToken);

                if (existing != null)
                {
                    if (existing.Status == ApprovalStatus.Approved)
                    {
                        // Already approved by designated manager
                        continue;
                    }
                    if (existing.Status == ApprovalStatus.Pending)
                    {
                        return Result<EvaluateWorkflowResult>.Success(new EvaluateWorkflowResult(
                            true,
                            existing.Id,
                            reason,
                            rule.RequiredApproverRole));
                    }
                }

                // Create new pending approval request
                var request = new ApprovalRequest(
                    Guid.NewGuid(),
                    tenantId,
                    normalizedType,
                    entityId,
                    rule.Id,
                    triggerVal,
                    requestedBy);

                await _dbContext.ApprovalRequests.AddAsync(request, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return Result<EvaluateWorkflowResult>.Success(new EvaluateWorkflowResult(
                    true,
                    request.Id,
                    reason,
                    rule.RequiredApproverRole));
            }
        }

        // No rules triggered; transaction is clear to proceed
        return Result<EvaluateWorkflowResult>.Success(new EvaluateWorkflowResult(
            false,
            null,
            null,
            null));
    }

    public async Task<Result<List<ApprovalRequestDto>>> GetPendingApprovalsAsync(string? entityType = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ApprovalRequests
            .Include(a => a.Rule)
            .Where(a => a.Status == ApprovalStatus.Pending);

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(a => a.EntityType == entityType.Trim());
        }

        var list = await query
            .OrderByDescending(a => a.RequestedAt)
            .Select(a => new ApprovalRequestDto(
                a.Id,
                a.EntityType,
                a.EntityId,
                a.RuleId,
                a.Rule != null ? a.Rule.RuleName : "Default Rule",
                a.Rule != null ? a.Rule.RequiredApproverRole : "TenantAdmin",
                a.TriggerValue,
                a.Status,
                a.RequestedBy,
                a.RequestedAt,
                a.ReviewedBy,
                a.ReviewedAt,
                a.Comments))
            .ToListAsync(cancellationToken);

        return Result<List<ApprovalRequestDto>>.Success(list);
    }

    public async Task<Result<ApprovalRequestDto>> GetApprovalRequestAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await _dbContext.ApprovalRequests
            .Include(a => a.Rule)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (request == null)
        {
            return Result<ApprovalRequestDto>.Failure(Error.NotFound("ApprovalRequest", id));
        }

        var dto = new ApprovalRequestDto(
            request.Id,
            request.EntityType,
            request.EntityId,
            request.RuleId,
            request.Rule != null ? request.Rule.RuleName : "Default Rule",
            request.Rule != null ? request.Rule.RequiredApproverRole : "TenantAdmin",
            request.TriggerValue,
            request.Status,
            request.RequestedBy,
            request.RequestedAt,
            request.ReviewedBy,
            request.ReviewedAt,
            request.Comments);

        return Result<ApprovalRequestDto>.Success(dto);
    }

    public async Task<Result<ApprovalRequestDto>> ReviewApprovalAsync(Guid id, ReviewApprovalRequest review, string reviewerName, CancellationToken cancellationToken = default)
    {
        var request = await _dbContext.ApprovalRequests
            .Include(a => a.Rule)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (request == null)
        {
            return Result<ApprovalRequestDto>.Failure(Error.NotFound("ApprovalRequest", id));
        }

        if (review.Approve)
        {
            request.Approve(reviewerName, review.Comments);
        }
        else
        {
            request.Reject(reviewerName, review.Comments ?? "Rejected by approver");
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new ApprovalRequestDto(
            request.Id,
            request.EntityType,
            request.EntityId,
            request.RuleId,
            request.Rule != null ? request.Rule.RuleName : "Default Rule",
            request.Rule != null ? request.Rule.RequiredApproverRole : "TenantAdmin",
            request.TriggerValue,
            request.Status,
            request.RequestedBy,
            request.RequestedAt,
            request.ReviewedBy,
            request.ReviewedAt,
            request.Comments);

        return Result<ApprovalRequestDto>.Success(dto);
    }
}
