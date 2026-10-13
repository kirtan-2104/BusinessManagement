using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Tax.Services;

public class TaxRateService : ITaxRateService
{
    private readonly TaxDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public TaxRateService(
        TaxDbContext db,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<TaxRateDto>> GetRatesAsync(
        TaxRegime? regime = null,
        bool activeOnly = false,
        CancellationToken ct = default)
    {
        var query = _db.TaxRates.AsNoTracking();

        if (regime.HasValue)
            query = query.Where(r => r.Regime == regime.Value);

        if (activeOnly)
            query = query.Where(r => r.IsActive);

        var list = await query
            .OrderBy(r => r.RatePercent)
            .ThenBy(r => r.Code)
            .ToListAsync(ct);

        return list.Select(MapToDto).ToList();
    }

    public async Task<TaxRateDto?> GetRateByIdAsync(Guid id, CancellationToken ct = default)
    {
        var rate = await _db.TaxRates.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        return rate != null ? MapToDto(rate) : null;
    }

    public async Task<TaxRateDto?> GetEffectiveRateAsync(
        string code,
        DateTime transactionDate,
        CancellationToken ct = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var rate = await _db.TaxRates
            .AsNoTracking()
            .Where(r => r.Code == normalizedCode && r.IsActive)
            .Where(r => r.EffectiveFrom <= transactionDate && (r.EffectiveTo == null || r.EffectiveTo >= transactionDate))
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

        return rate != null ? MapToDto(rate) : null;
    }

    public async Task<TaxRateDto> CreateRateAsync(CreateTaxRateRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _db.TaxRates.AnyAsync(r => r.Code == code, ct);
        if (exists)
            throw new InvalidOperationException($"Tax rate with code '{code}' already exists.");

        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        var entity = new TaxRate(
            tenantId: _tenantContext.TenantId,
            code: code,
            name: request.Name,
            regime: request.Regime,
            ratePercent: request.RatePercent,
            cgstRate: request.CgstRate,
            sgstRate: request.SgstRate,
            igstRate: request.IgstRate,
            effectiveFrom: request.EffectiveFrom,
            effectiveTo: request.EffectiveTo,
            vatRate: request.VatRate,
            cessRate: request.CessRate,
            isSystem: false,
            description: request.Description,
            createdBy: userId
        );

        _db.TaxRates.Add(entity);
        await _db.SaveChangesAsync(ct);

        return MapToDto(entity);
    }

    public async Task<TaxRateDto> UpdateRateAsync(Guid id, UpdateTaxRateRequest request, CancellationToken ct = default)
    {
        var rate = await _db.TaxRates.FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Tax rate with ID '{id}' was not found.");

        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        rate.Update(
            name: request.Name,
            ratePercent: request.RatePercent,
            cgstRate: request.CgstRate,
            sgstRate: request.SgstRate,
            igstRate: request.IgstRate,
            effectiveFrom: request.EffectiveFrom,
            effectiveTo: request.EffectiveTo,
            vatRate: request.VatRate,
            cessRate: request.CessRate,
            isActive: request.IsActive,
            description: request.Description,
            updatedBy: userId
        );

        await _db.SaveChangesAsync(ct);
        return MapToDto(rate);
    }

    public async Task<int> SeedStandardRatesAsync(CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        var baseDate = new DateTime(2017, 7, 1, 0, 0, 0, DateTimeKind.Utc); // GST launch date in India

        var standardRates = new List<TaxRate>
        {
            new(tenantId, "GST_0", "GST 0% (Nil Rated)", TaxRegime.GST_India, 0.00m, 0.00m, 0.00m, 0.00m, baseDate, isSystem: true, description: "Nil rated / exempted goods and services", createdBy: userId),
            new(tenantId, "GST_5", "GST 5% (Concessional)", TaxRegime.GST_India, 5.00m, 2.50m, 2.50m, 5.00m, baseDate, isSystem: true, description: "Essential commodities and goods transport", createdBy: userId),
            new(tenantId, "GST_12", "GST 12% (Standard Concessional)", TaxRegime.GST_India, 12.00m, 6.00m, 6.00m, 12.00m, baseDate, isSystem: true, description: "Standard processed items", createdBy: userId),
            new(tenantId, "GST_18", "GST 18% (Standard Industrial)", TaxRegime.GST_India, 18.00m, 9.00m, 9.00m, 18.00m, baseDate, isSystem: true, description: "Plastics polymers, capital goods, and general services", createdBy: userId),
            new(tenantId, "GST_28", "GST 28% (Luxury / Higher)", TaxRegime.GST_India, 28.00m, 14.00m, 14.00m, 28.00m, baseDate, isSystem: true, description: "Luxury and demerit goods", createdBy: userId),
            new(tenantId, "VAT_20", "Standard VAT 20%", TaxRegime.VAT_Standard, 20.00m, 0.00m, 0.00m, 0.00m, baseDate, vatRate: 20.00m, isSystem: true, description: "Standard international VAT", createdBy: userId),
            new(tenantId, "VAT_5", "Reduced VAT 5%", TaxRegime.VAT_Standard, 5.00m, 0.00m, 0.00m, 0.00m, baseDate, vatRate: 5.00m, isSystem: true, description: "Reduced international VAT / UAE standard", createdBy: userId)
        };

        var existingCodes = await _db.TaxRates
            .Select(r => r.Code)
            .ToListAsync(ct);

        var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
        int added = 0;

        foreach (var rate in standardRates)
        {
            if (!existingSet.Contains(rate.Code))
            {
                _db.TaxRates.Add(rate);
                added++;
            }
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(ct);
        }

        return added;
    }

    private static TaxRateDto MapToDto(TaxRate r) => new(
        r.Id,
        r.Code,
        r.Name,
        r.Regime,
        r.RatePercent,
        r.CgstRate,
        r.SgstRate,
        r.IgstRate,
        r.VatRate,
        r.CessRate,
        r.EffectiveFrom,
        r.EffectiveTo,
        r.IsActive,
        r.IsSystem,
        r.Description
    );
}
