using BusinessManagement.Modules.Services.Entities;

namespace BusinessManagement.Modules.Services.DTOs;

public record CreateServiceContractRequest(
    string ContractNumber,
    Guid ClientId,
    string ClientName,
    string Title,
    DateTime StartDate,
    DateTime EndDate,
    decimal RetainerAmount,
    BillingCycle BillingCycle = BillingCycle.Monthly,
    Guid? ProjectId = null,
    string? TermsAndConditions = null
);

public record ServiceContractDto(
    Guid Id,
    string ContractNumber,
    Guid ClientId,
    string ClientName,
    Guid? ProjectId,
    string Title,
    DateTime StartDate,
    DateTime EndDate,
    decimal RetainerAmount,
    BillingCycle BillingCycle,
    bool IsActive,
    string? TermsAndConditions
);

public record CreateExpenseClaimRequest(
    Guid ProjectId,
    DateTime ExpenseDate,
    string Category,
    decimal Amount,
    string Currency,
    bool IsClientBillable,
    decimal MarkupPercent,
    string Description,
    string? ReceiptAttachmentUrl = null
);

public record ProjectExpenseClaimDto(
    Guid Id,
    Guid ProjectId,
    string ProjectCode,
    string ProjectName,
    Guid UserId,
    string UserName,
    DateTime ExpenseDate,
    string Category,
    decimal Amount,
    string Currency,
    bool IsClientBillable,
    decimal MarkupPercent,
    decimal BilledAmount,
    string Description,
    string? ReceiptAttachmentUrl,
    ExpenseClaimStatus Status,
    Guid? ApprovedByUserId,
    DateTime? ApprovedAt,
    string? RejectionReason,
    Guid? SalesInvoiceId
);

public record GenerateServiceInvoiceRequest(
    List<Guid>? TimesheetIds = null,
    List<Guid>? MilestoneIds = null,
    List<Guid>? ExpenseClaimIds = null,
    string? InvoiceNotes = null
);

public record ServiceInvoiceResultDto(
    Guid ProjectId,
    string ProjectCode,
    string ClientName,
    int BilledTimesheetsCount,
    int BilledMilestonesCount,
    int BilledExpensesCount,
    decimal TotalLaborAmount,
    decimal TotalMilestoneAmount,
    decimal TotalExpenseAmount,
    decimal TotalInvoiceAmount,
    string InvoiceReferenceCode
);
