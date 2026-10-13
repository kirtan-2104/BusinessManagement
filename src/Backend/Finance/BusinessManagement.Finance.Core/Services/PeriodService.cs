using BusinessManagement.Finance.Core.DTOs;
using BusinessManagement.Finance.Core.Entities;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Core.Services;

public class PeriodService : IPeriodService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PeriodService(FinanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<FiscalYearDto>> GetFiscalYearsAsync(CancellationToken ct = default)
    {
        var years = await _db.FiscalYears
            .Include(y => y.Periods)
            .AsNoTracking()
            .OrderByDescending(y => y.StartDate)
            .ToListAsync(ct);

        return years.Select(MapToDto).ToList();
    }

    public async Task<FiscalYearDto?> GetFiscalYearByIdAsync(Guid id, CancellationToken ct = default)
    {
        var year = await _db.FiscalYears
            .Include(y => y.Periods)
            .AsNoTracking()
            .FirstOrDefaultAsync(y => y.Id == id, ct);

        return year == null ? null : MapToDto(year);
    }

    public async Task<FiscalYearDto> CreateFiscalYearAsync(CreateFiscalYearDto dto, CancellationToken ct = default)
    {
        if (dto.EndDate <= dto.StartDate)
            throw new ArgumentException("Fiscal year end date must be after start date.");

        var tenantId = _tenantContext.TenantId;

        var existingOverlap = await _db.FiscalYears
            .AnyAsync(y => (dto.StartDate >= y.StartDate && dto.StartDate <= y.EndDate) ||
                           (dto.EndDate >= y.StartDate && dto.EndDate <= y.EndDate), ct);

        if (existingOverlap)
            throw new InvalidOperationException("The specified fiscal year date range overlaps with an existing fiscal year.");

        var fiscalYear = new FiscalYear(
            Guid.NewGuid(),
            tenantId,
            dto.Name,
            dto.StartDate,
            dto.EndDate);

        // Auto-generate monthly financial periods
        var current = dto.StartDate.Date;
        int periodNumber = 1;

        while (current < dto.EndDate.Date && periodNumber <= 12)
        {
            var nextMonth = current.AddMonths(1);
            var periodEnd = nextMonth.AddDays(-1);
            if (periodEnd > dto.EndDate.Date || periodNumber == 12)
            {
                periodEnd = dto.EndDate.Date;
            }

            var periodName = $"{current:MMM yyyy}";
            var period = new FinancialPeriod(
                Guid.NewGuid(),
                tenantId,
                fiscalYear.Id,
                periodNumber,
                periodName,
                current,
                periodEnd,
                FiscalPeriodStatus.Open);

            fiscalYear.Periods.Add(period);

            current = periodEnd.AddDays(1);
            periodNumber++;
        }

        _db.FiscalYears.Add(fiscalYear);
        await _db.SaveChangesAsync(ct);

        return (await GetFiscalYearByIdAsync(fiscalYear.Id, ct))!;
    }

    public async Task<bool> CloseFiscalYearAsync(Guid id, CancellationToken ct = default)
    {
        var year = await _db.FiscalYears
            .Include(y => y.Periods)
            .FirstOrDefaultAsync(y => y.Id == id, ct);

        if (year == null) return false;

        year.CloseYear();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ClosePeriodAsync(Guid periodId, CancellationToken ct = default)
    {
        var period = await _db.FinancialPeriods
            .Include(p => p.FiscalYear)
            .FirstOrDefaultAsync(p => p.Id == periodId, ct);

        if (period == null) return false;

        period.Close();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> LockPeriodAsync(Guid periodId, CancellationToken ct = default)
    {
        var period = await _db.FinancialPeriods
            .Include(p => p.FiscalYear)
            .FirstOrDefaultAsync(p => p.Id == periodId, ct);

        if (period == null) return false;

        period.Lock();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ReopenPeriodAsync(Guid periodId, CancellationToken ct = default)
    {
        var period = await _db.FinancialPeriods
            .Include(p => p.FiscalYear)
            .FirstOrDefaultAsync(p => p.Id == periodId, ct);

        if (period == null) return false;

        period.Reopen();
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task EnsurePeriodOpenAsync(DateTime date, CancellationToken ct = default)
    {
        var d = date.Date;

        var period = await _db.FinancialPeriods
            .Include(p => p.FiscalYear)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => d >= p.StartDate && d <= p.EndDate, ct);

        if (period == null)
        {
            // If no fiscal years exist at all, auto-create current fiscal year
            var anyYearExists = await _db.FiscalYears.AnyAsync(ct);
            if (!anyYearExists)
            {
                var startYear = d.Month >= 4 ? d.Year : d.Year - 1;
                var startDate = new DateTime(startYear, 4, 1);
                var endDate = new DateTime(startYear + 1, 3, 31);
                await CreateFiscalYearAsync(new CreateFiscalYearDto(
                    $"FY {startYear}-{startYear + 1}",
                    startDate,
                    endDate), ct);

                period = await _db.FinancialPeriods
                    .Include(p => p.FiscalYear)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => d >= p.StartDate && d <= p.EndDate, ct);
            }
        }

        if (period == null)
        {
            throw new InvalidOperationException(
                $"Posting blocked: No financial period defined covering date {d:yyyy-MM-dd} (BR-FIN-03).");
        }

        if (period.FiscalYear != null && period.FiscalYear.IsClosed)
        {
            throw new InvalidOperationException(
                $"Posting blocked: Fiscal year '{period.FiscalYear.Name}' is closed (BR-FIN-03).");
        }

        if (period.Status == FiscalPeriodStatus.Closed)
        {
            throw new InvalidOperationException(
                $"Posting blocked: Financial period '{period.Name}' is CLOSED (BR-FIN-03).");
        }

        if (period.Status == FiscalPeriodStatus.Locked)
        {
            throw new InvalidOperationException(
                $"Posting blocked: Financial period '{period.Name}' is LOCKED (BR-FIN-03).");
        }
    }

    private static FiscalYearDto MapToDto(FiscalYear y) => new(
        y.Id,
        y.Name,
        y.StartDate,
        y.EndDate,
        y.IsClosed,
        y.Periods.OrderBy(p => p.PeriodNumber).Select(MapPeriodToDto).ToList());

    private static FinancialPeriodDto MapPeriodToDto(FinancialPeriod p) => new(
        p.Id,
        p.FiscalYearId,
        p.PeriodNumber,
        p.Name,
        p.StartDate,
        p.EndDate,
        p.Status,
        p.Status == FiscalPeriodStatus.Open);
}
