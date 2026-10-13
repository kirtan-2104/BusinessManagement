using BusinessManagement.Finance.Core.DTOs;

namespace BusinessManagement.Finance.Core.Services;

public interface IPeriodService
{
    Task<IReadOnlyList<FiscalYearDto>> GetFiscalYearsAsync(CancellationToken ct = default);

    Task<FiscalYearDto?> GetFiscalYearByIdAsync(Guid id, CancellationToken ct = default);

    Task<FiscalYearDto> CreateFiscalYearAsync(CreateFiscalYearDto dto, CancellationToken ct = default);

    Task<bool> CloseFiscalYearAsync(Guid id, CancellationToken ct = default);

    Task<bool> ClosePeriodAsync(Guid periodId, CancellationToken ct = default);

    Task<bool> LockPeriodAsync(Guid periodId, CancellationToken ct = default);

    Task<bool> ReopenPeriodAsync(Guid periodId, CancellationToken ct = default);

    Task EnsurePeriodOpenAsync(DateTime date, CancellationToken ct = default);
}
