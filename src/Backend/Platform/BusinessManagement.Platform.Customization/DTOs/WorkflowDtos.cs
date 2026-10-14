using BusinessManagement.Platform.Customization.Enums;

namespace BusinessManagement.Platform.Customization.DTOs;

public record ApprovalRuleDto(
    Guid Id,
    string EntityType,
    string RuleName,
    WorkflowTriggerCondition TriggerCondition,
    decimal ThresholdValue,
    string RequiredApproverRole,
    int Priority,
    bool IsActive);

public record CreateApprovalRuleRequest(
    string EntityType,
    string RuleName,
    WorkflowTriggerCondition TriggerCondition,
    decimal ThresholdValue,
    string RequiredApproverRole,
    int Priority = 0);

public record UpdateApprovalRuleRequest(
    string RuleName,
    WorkflowTriggerCondition TriggerCondition,
    decimal ThresholdValue,
    string RequiredApproverRole,
    int Priority,
    bool IsActive);

public record ApprovalRequestDto(
    Guid Id,
    string EntityType,
    Guid EntityId,
    Guid RuleId,
    string RuleName,
    string RequiredApproverRole,
    decimal TriggerValue,
    ApprovalStatus Status,
    string RequestedBy,
    DateTime RequestedAt,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    string? Comments);

public record ReviewApprovalRequest(
    bool Approve,
    string? Comments);

public record EvaluateWorkflowResult(
    bool RequiresApproval,
    Guid? ApprovalRequestId,
    string? Reason,
    string? RequiredApproverRole);
