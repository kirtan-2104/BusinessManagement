using BusinessManagement.Finance.Core.Entities;

namespace BusinessManagement.Finance.Core.DTOs;

public record FiscalYearDto(
    Guid Id,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    bool IsClosed,
    IReadOnlyList<FinancialPeriodDto> Periods);

public record FinancialPeriodDto(
    Guid Id,
    Guid FiscalYearId,
    int PeriodNumber,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    FiscalPeriodStatus Status,
    bool IsOpen);

public record CreateFiscalYearDto(
    string Name,
    DateTime StartDate,
    DateTime EndDate);
