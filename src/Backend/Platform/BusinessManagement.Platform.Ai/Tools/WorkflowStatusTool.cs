using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.Platform.Customization.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Ai.Tools;

public class WorkflowStatusTool : IAiTool
{
    private readonly CustomizationDbContext _customizationDb;

    public string Name => "query_workflow_approvals";
    public string Description => "Queries pending approval queues, document approval bottlenecks, and active governance rules.";
    public string? RequiredPermission => "APPROVAL_VIEW";

    public Dictionary<string, string> ParameterDescriptions => new()
    {
        ["status"] = "Optional status filter (e.g. Pending, Approved, Rejected, default Pending)."
    };

    public WorkflowStatusTool(CustomizationDbContext customizationDb)
    {
        _customizationDb = customizationDb;
    }

    public async Task<AiToolResult> ExecuteAsync(Dictionary<string, object?> arguments, CancellationToken cancellationToken = default)
    {
        string statusStr = arguments.TryGetValue("status", out var sVal) ? sVal?.ToString() ?? "Pending" : "Pending";
        var filterStatus = Enum.TryParse<ApprovalStatus>(statusStr, true, out var parsedStatus)
            ? parsedStatus
            : ApprovalStatus.Pending;

        var requests = await _customizationDb.ApprovalRequests
            .AsNoTracking()
            .Where(r => r.Status == filterStatus)
            .OrderByDescending(r => r.RequestedAt)
            .Take(10)
            .Select(r => new
            {
                r.Id,
                r.EntityType,
                r.EntityId,
                r.TriggerValue,
                Status = r.Status.ToString(),
                r.RequestedBy,
                r.RequestedAt
            })
            .ToListAsync(cancellationToken);

        var activeRulesCount = await _customizationDb.ApprovalRules
            .AsNoTracking()
            .CountAsync(r => r.IsActive, cancellationToken);

        var summary = $"Workflow Engine: Found {requests.Count} approval request(s) with status '{filterStatus}'. There are {activeRulesCount} active approval rule(s) protecting operations.";

        var dataCard = new AiDataCardDto(
            "Table",
            "Approval Workflow Queue",
            $"Requests with status: {filterStatus}",
            new
            {
                FilterStatus = filterStatus.ToString(),
                PendingCount = requests.Count,
                ActiveRulesCount = activeRulesCount,
                Requests = requests
            }
        );

        return new AiToolResult(true, summary, requests, dataCard);
    }
}
