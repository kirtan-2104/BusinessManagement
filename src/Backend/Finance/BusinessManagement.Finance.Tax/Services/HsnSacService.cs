using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Tax.Services;

public class HsnSacService : IHsnSacService
{
    private readonly TaxDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;

    public HsnSacService(
        TaxDbContext db,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
    }

    public async Task<IReadOnlyList<HsnSacCodeDto>> GetCodesAsync(
        string? search = null,
        HsnSacType? type = null,
        string? chapter = null,
        bool activeOnly = false,
        CancellationToken ct = default)
    {
        var query = _db.HsnSacCodes.AsNoTracking();

        if (type.HasValue)
            query = query.Where(h => h.Type == type.Value);

        if (!string.IsNullOrWhiteSpace(chapter))
            query = query.Where(h => h.Chapter == chapter.Trim());

        if (activeOnly)
            query = query.Where(h => h.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(h => h.Code.Contains(s) || h.Description.Contains(s));
        }

        var list = await query
            .OrderBy(h => h.Type)
            .ThenBy(h => h.Code)
            .ToListAsync(ct);

        return list.Select(MapToDto).ToList();
    }

    public async Task<HsnSacCodeDto?> GetCodeByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var item = await _db.HsnSacCodes.AsNoTracking().FirstOrDefaultAsync(h => h.Code == normalized, ct);
        return item != null ? MapToDto(item) : null;
    }

    public async Task<HsnSacCodeDto> CreateCodeAsync(CreateHsnSacRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var exists = await _db.HsnSacCodes.AnyAsync(h => h.Code == code, ct);
        if (exists)
            throw new InvalidOperationException($"HSN/SAC code '{code}' already exists.");

        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        var entity = new HsnSacCode(
            tenantId: _tenantContext.TenantId,
            code: code,
            type: request.Type,
            description: request.Description,
            chapter: request.Chapter,
            heading: request.Heading,
            defaultTaxRateId: request.DefaultTaxRateId,
            defaultRatePercent: request.DefaultRatePercent,
            isReverseChargeDefault: request.IsReverseChargeDefault,
            isSystem: false,
            createdBy: userId
        );

        _db.HsnSacCodes.Add(entity);
        await _db.SaveChangesAsync(ct);

        return MapToDto(entity);
    }

    public async Task<HsnSacCodeDto> UpdateCodeAsync(Guid id, UpdateHsnSacRequest request, CancellationToken ct = default)
    {
        var item = await _db.HsnSacCodes.FirstOrDefaultAsync(h => h.Id == id, ct)
            ?? throw new KeyNotFoundException($"HSN/SAC code with ID '{id}' was not found.");

        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";
        item.Update(
            description: request.Description,
            chapter: request.Chapter,
            heading: request.Heading,
            defaultTaxRateId: request.DefaultTaxRateId,
            defaultRatePercent: request.DefaultRatePercent,
            isReverseChargeDefault: request.IsReverseChargeDefault,
            isActive: request.IsActive,
            updatedBy: userId
        );

        await _db.SaveChangesAsync(ct);
        return MapToDto(item);
    }

    public async Task<int> SeedPlasticsHsnCatalogAsync(CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId;
        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";

        var standardCatalog = new List<HsnSacCode>
        {
            // Polymers & Plastics (Chapter 39)
            new(tenantId, "3901", HsnSacType.HSN, "Polymers of ethylene, in primary forms (LDPE, LLDPE, HDPE granules)", chapter: "39", heading: "01", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3902", HsnSacType.HSN, "Polymers of propylene or other olefins, in primary forms (PP granules / copolymer)", chapter: "39", heading: "02", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3903", HsnSacType.HSN, "Polymers of styrene, in primary forms (Polystyrene, GPPS, HIPS, EPS)", chapter: "39", heading: "03", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3904", HsnSacType.HSN, "Polymers of vinyl chloride or halogenated olefins (PVC resin / compound)", chapter: "39", heading: "04", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3907", HsnSacType.HSN, "Polyacetals, other polyethers and epoxide resins; polycarbonates, alkyds, polyester", chapter: "39", heading: "07", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3920", HsnSacType.HSN, "Other plates, sheets, film, foil and strip, of plastics, non-cellular", chapter: "39", heading: "20", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3923", HsnSacType.HSN, "Articles for the conveyance or packing of goods, of plastics; stoppers, lids, caps", chapter: "39", heading: "23", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),
            new(tenantId, "3926", HsnSacType.HSN, "Other articles of plastics and articles of other materials of headings 3901 to 3914", chapter: "39", heading: "26", defaultRatePercent: 18.00m, isSystem: true, createdBy: userId),

            // Services (SAC)
            new(tenantId, "9965", HsnSacType.SAC, "Goods transport services (GTA) by road (attracts RCM)", chapter: "99", heading: "65", defaultRatePercent: 5.00m, isReverseChargeDefault: true, isSystem: true, createdBy: userId),
            new(tenantId, "9983", HsnSacType.SAC, "Other professional, technical and business services (Consulting / Software)", chapter: "99", heading: "83", defaultRatePercent: 18.00m, isReverseChargeDefault: false, isSystem: true, createdBy: userId),
            new(tenantId, "9982", HsnSacType.SAC, "Legal and accounting services (attracts RCM for advocate services)", chapter: "99", heading: "82", defaultRatePercent: 18.00m, isReverseChargeDefault: true, isSystem: true, createdBy: userId)
        };

        var existingCodes = await _db.HsnSacCodes.Select(h => h.Code).ToListAsync(ct);
        var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
        int added = 0;

        foreach (var item in standardCatalog)
        {
            if (!existingSet.Contains(item.Code))
            {
                _db.HsnSacCodes.Add(item);
                added++;
            }
        }

        // Also seed standard exemption reasons if missing
        var existingExemptions = await _db.TaxExemptionReasons.Select(e => e.Code).ToListAsync(ct);
        var existingExemptSet = new HashSet<string>(existingExemptions, StringComparer.OrdinalIgnoreCase);

        var standardExemptions = new List<TaxExemptionReason>
        {
            new(tenantId, "NIL_RATED", "Nil Rated Supply (0% Statutory Rate)", "Notification No. 2/2017-Central Tax (Rate)", isSystem: true, createdBy: userId),
            new(tenantId, "EXEMPT_SUPPLY", "Exempted Supply (Wholly Exempt by Notification)", "Section 11 of CGST Act", isSystem: true, createdBy: userId),
            new(tenantId, "NON_GST_SUPPLY", "Non-GST Supply (Out of scope of GST)", "Schedule III of CGST Act", isSystem: true, createdBy: userId),
            new(tenantId, "SEZ_ZERO_RATED", "Special Economic Zone Zero-Rated Supply", "Section 16 of IGST Act", isSystem: true, createdBy: userId)
        };

        foreach (var ex in standardExemptions)
        {
            if (!existingExemptSet.Contains(ex.Code))
            {
                _db.TaxExemptionReasons.Add(ex);
                added++;
            }
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(ct);
        }

        return added;
    }

    public async Task<IReadOnlyList<TaxExemptionReasonDto>> GetExemptionReasonsAsync(CancellationToken ct = default)
    {
        // Check if seeded
        var exemptions = await _db.TaxExemptionReasons.AsNoTracking().Where(e => e.IsActive).ToListAsync(ct);
        if (exemptions.Count == 0)
        {
            await SeedPlasticsHsnCatalogAsync(ct);
            exemptions = await _db.TaxExemptionReasons.AsNoTracking().Where(e => e.IsActive).ToListAsync(ct);
        }

        return exemptions.Select(e => new TaxExemptionReasonDto(e.Id, e.Code, e.Name, e.LegalReference, e.IsActive)).ToList();
    }

    private static HsnSacCodeDto MapToDto(HsnSacCode h) => new(
        h.Id,
        h.Code,
        h.Type,
        h.Description,
        h.Chapter,
        h.Heading,
        h.DefaultTaxRateId,
        h.DefaultRatePercent,
        h.IsReverseChargeDefault,
        h.IsActive,
        h.IsSystem
    );
}
