using System.Text.RegularExpressions;
using BusinessManagement.Finance.Tax.DTOs;
using BusinessManagement.Finance.Tax.Entities;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.SharedKernel.Application;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Finance.Tax.Services;

public partial class TenantTaxConfigurationService : ITenantTaxConfigurationService
{
    private readonly TaxDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITaxCalculator _taxCalculator;

    // Standard 15-character Indian GSTIN pattern
    [GeneratedRegex(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$", RegexOptions.IgnoreCase)]
    private static partial Regex GstinRegex();

    public TenantTaxConfigurationService(
        TaxDbContext db,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        ITaxCalculator taxCalculator)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _taxCalculator = taxCalculator;
    }

    public async Task<TenantTaxConfigurationDto> GetConfigurationAsync(CancellationToken ct = default)
    {
        var config = await _db.TenantTaxConfigurations.FirstOrDefaultAsync(ct);

        if (config == null)
        {
            var tenantId = _tenantContext.TenantId;
            var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";

            config = new TenantTaxConfiguration(
                tenantId: tenantId,
                taxRegime: TaxRegime.GST_India,
                taxRegistrationNumber: "27AAPFU0939F1ZV",
                registeredCountryCode: "IN",
                registeredStateCode: "27", // Maharashtra
                legalName: "Enterprise Polymers & Trading",
                tradeName: "EPT Plastics",
                panNumber: "AAPFU0939F",
                isCompositionScheme: false,
                isTaxInclusivePricing: false,
                enableRcm: true,
                caVerificationAcknowledged: true,
                createdBy: userId
            );

            _db.TenantTaxConfigurations.Add(config);
            await _db.SaveChangesAsync(ct);
        }

        return MapToDto(config);
    }

    public async Task<TenantTaxConfigurationDto> UpdateConfigurationAsync(
        UpdateTaxConfigurationRequest request,
        CancellationToken ct = default)
    {
        var config = await _db.TenantTaxConfigurations.FirstOrDefaultAsync(ct);
        var userId = _currentUserContext.UserId?.ToString() ?? "SYSTEM";

        var stateCode = request.RegisteredStateCode;
        string? panNumber = request.PanNumber;

        if (request.TaxRegime == TaxRegime.GST_India)
        {
            var gstin = request.TaxRegistrationNumber.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(gstin) && gstin.Length == 15)
            {
                if (string.IsNullOrWhiteSpace(stateCode))
                {
                    stateCode = _taxCalculator.ExtractStateCodeFromGstin(gstin) ?? stateCode;
                }

                if (string.IsNullOrWhiteSpace(panNumber) && gstin.Length >= 12)
                {
                    panNumber = gstin.Substring(2, 10);
                }
            }
        }

        if (config == null)
        {
            config = new TenantTaxConfiguration(
                tenantId: _tenantContext.TenantId,
                taxRegime: request.TaxRegime,
                taxRegistrationNumber: request.TaxRegistrationNumber,
                registeredCountryCode: request.RegisteredCountryCode,
                registeredStateCode: stateCode,
                legalName: request.LegalName,
                tradeName: request.TradeName,
                panNumber: panNumber,
                isCompositionScheme: request.IsCompositionScheme,
                isTaxInclusivePricing: request.IsTaxInclusivePricing,
                enableRcm: request.EnableRcm,
                caVerificationAcknowledged: request.AcknowledgeCaVerification,
                createdBy: userId
            );
            _db.TenantTaxConfigurations.Add(config);
        }
        else
        {
            config.Update(
                taxRegime: request.TaxRegime,
                taxRegistrationNumber: request.TaxRegistrationNumber,
                registeredCountryCode: request.RegisteredCountryCode,
                registeredStateCode: stateCode,
                legalName: request.LegalName,
                tradeName: request.TradeName,
                panNumber: panNumber,
                isCompositionScheme: request.IsCompositionScheme,
                isTaxInclusivePricing: request.IsTaxInclusivePricing,
                enableRcm: request.EnableRcm,
                caVerificationAcknowledged: request.AcknowledgeCaVerification,
                updatedBy: userId
            );
        }

        await _db.SaveChangesAsync(ct);
        return MapToDto(config);
    }

    public Task<bool> ValidateGstinAsync(string gstin, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(gstin)) return Task.FromResult(false);
        var normalized = gstin.Trim().ToUpperInvariant();
        return Task.FromResult(normalized.Length == 15 && GstinRegex().IsMatch(normalized));
    }

    private static TenantTaxConfigurationDto MapToDto(TenantTaxConfiguration c) => new(
        c.Id,
        c.TenantId,
        c.TaxRegime,
        c.TaxRegistrationNumber,
        c.RegisteredCountryCode,
        c.RegisteredStateCode,
        c.LegalName,
        c.TradeName,
        c.PanNumber,
        c.IsCompositionScheme,
        c.IsTaxInclusivePricing,
        c.EnableRcm,
        c.CaVerificationAcknowledged,
        c.CreatedAt,
        c.UpdatedAt
    );
}
