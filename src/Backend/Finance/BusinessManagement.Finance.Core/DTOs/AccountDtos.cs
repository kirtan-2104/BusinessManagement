using BusinessManagement.Finance.Core.Entities;

namespace BusinessManagement.Finance.Core.DTOs;

public record AccountDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    AccountClassification Classification,
    AccountCategory Category,
    Guid? ParentAccountId,
    string? ParentAccountCode,
    string? ParentAccountName,
    string Currency,
    bool IsActive,
    bool IsSystemAccount,
    bool IsReconciliationAccount,
    DateTime CreatedAt);

public record AccountTreeNodeDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    AccountClassification Classification,
    AccountCategory Category,
    string Currency,
    bool IsActive,
    bool IsSystemAccount,
    IReadOnlyList<AccountTreeNodeDto> Children);

public record CreateAccountDto(
    string Code,
    string Name,
    string? Description,
    AccountClassification Classification,
    AccountCategory Category,
    Guid? ParentAccountId = null,
    string Currency = "INR");

public record UpdateAccountDto(
    string Name,
    string? Description,
    AccountCategory Category,
    Guid? ParentAccountId = null);
