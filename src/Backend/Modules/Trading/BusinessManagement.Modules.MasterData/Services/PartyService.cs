using System.Text.RegularExpressions;
using BusinessManagement.Modules.MasterData.DTOs;
using BusinessManagement.Modules.MasterData.Entities;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.MasterData.Services;

public partial class PartyService : IPartyService
{
    private static readonly Regex GstRegex = GstRegexGenerated();
    private static readonly Regex PanRegex = PanRegexGenerated();

    [GeneratedRegex("^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$", RegexOptions.Compiled)]
    private static partial Regex GstRegexGenerated();

    [GeneratedRegex("^[A-Z]{5}[0-9]{4}[A-Z]{1}$", RegexOptions.Compiled)]
    private static partial Regex PanRegexGenerated();

    private readonly MasterDataDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public PartyService(MasterDataDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<PagedResult<PartyDto>>> GetPagedAsync(
        PartyFilter filter,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Parties.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToUpperInvariant();
            query = query.Where(p =>
                p.Code.Contains(search) ||
                p.Name.ToUpper().Contains(search) ||
                (p.GstNumber != null && p.GstNumber.Contains(search)) ||
                (p.City != null && p.City.ToUpper().Contains(search)));
        }

        if (filter.PartyType.HasValue)
        {
            // If filtering for Customer, show Customer (1) or Both (3)
            // If filtering for Supplier, show Supplier (2) or Both (3)
            if (filter.PartyType.Value == PartyType.Customer)
            {
                query = query.Where(p => p.PartyType == PartyType.Customer || p.PartyType == PartyType.Both);
            }
            else if (filter.PartyType.Value == PartyType.Supplier)
            {
                query = query.Where(p => p.PartyType == PartyType.Supplier || p.PartyType == PartyType.Both);
            }
            else
            {
                query = query.Where(p => p.PartyType == filter.PartyType.Value);
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.StateCode))
        {
            var stateCode = filter.StateCode.Trim();
            query = query.Where(p => p.StateCode == stateCode);
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == filter.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PartyDto(
                p.Id,
                p.Code,
                p.Name,
                p.PartyType,
                p.GstNumber,
                p.PanNumber,
                p.Email,
                p.Phone,
                p.ContactPerson,
                p.City,
                p.State,
                p.StateCode,
                p.Country,
                p.CreditLimit,
                p.CreditLimitCurrency,
                p.CreditDays,
                p.IsActive,
                p.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<PagedResult<PartyDto>>.Success(new PagedResult<PartyDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<PartyDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var party = await _dbContext.Parties
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (party == null)
            return Result<PartyDetailDto>.Failure(Error.NotFound("Party", $"Party with ID '{id}' was not found."));

        return Result<PartyDetailDto>.Success(new PartyDetailDto(
            party.Id,
            party.Code,
            party.Name,
            party.PartyType,
            party.GstNumber,
            party.PanNumber,
            party.Email,
            party.Phone,
            party.ContactPerson,
            party.BillingAddress,
            party.ShippingAddress,
            party.City,
            party.State,
            party.StateCode,
            party.PostalCode,
            party.Country,
            party.CreditLimit,
            party.CreditLimitCurrency,
            party.CreditDays,
            party.IsActive,
            party.CreatedAt,
            party.CreatedBy));
    }

    public async Task<Result<PartyDetailDto>> CreateAsync(CreatePartyRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return Result<PartyDetailDto>.Failure(Error.Validation("Code", "Party code is required."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<PartyDetailDto>.Failure(Error.Validation("Name", "Party name is required."));

        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Parties
            .AnyAsync(p => p.Code == normalizedCode, cancellationToken);

        if (codeExists)
            return Result<PartyDetailDto>.Failure(Error.Conflict("PartyCodeExists", $"Party with code '{normalizedCode}' already exists."));

        string? normalizedGst = request.GstNumber?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(normalizedGst))
        {
            if (normalizedGst.Length != 15 || !GstRegex.IsMatch(normalizedGst))
                return Result<PartyDetailDto>.Failure(Error.Validation("GstNumber", "Invalid GSTIN format. Standard 15-character format required (e.g., 27AABCU9603R1ZM)."));
        }

        string? normalizedPan = request.PanNumber?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(normalizedPan))
        {
            if (normalizedPan.Length != 10 || !PanRegex.IsMatch(normalizedPan))
                return Result<PartyDetailDto>.Failure(Error.Validation("PanNumber", "Invalid PAN format. Standard 10-character format required (e.g., AABCU9603R)."));
        }

        if (request.CreditLimit < 0)
            return Result<PartyDetailDto>.Failure(Error.Validation("CreditLimit", "Credit limit cannot be negative."));

        if (request.CreditDays < 0)
            return Result<PartyDetailDto>.Failure(Error.Validation("CreditDays", "Credit days cannot be negative."));

        var party = new Party(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            normalizedCode,
            request.Name.Trim(),
            request.PartyType,
            normalizedGst,
            request.State?.Trim(),
            request.StateCode?.Trim(),
            request.CreditLimit,
            request.CreditDays,
            string.IsNullOrWhiteSpace(request.CurrencyCode) ? "INR" : request.CurrencyCode.Trim().ToUpperInvariant());

        party.UpdateDetails(
            request.Name.Trim(),
            request.PartyType,
            request.BillingAddress?.Trim(),
            request.ShippingAddress?.Trim(),
            request.City?.Trim(),
            request.State?.Trim(),
            request.StateCode?.Trim(),
            request.PostalCode?.Trim(),
            string.IsNullOrWhiteSpace(request.Country) ? "IND" : request.Country.Trim().ToUpperInvariant());

        party.UpdateTaxIdentification(normalizedGst, normalizedPan);
        party.UpdateContact(request.Email, request.Phone, request.ContactPerson);

        _dbContext.Parties.Add(party);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(party.Id, cancellationToken);
    }

    public async Task<Result<PartyDetailDto>> UpdateAsync(Guid id, UpdatePartyRequest request, CancellationToken cancellationToken = default)
    {
        var party = await _dbContext.Parties.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (party == null)
            return Result<PartyDetailDto>.Failure(Error.NotFound("Party", $"Party with ID '{id}' was not found."));

        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<PartyDetailDto>.Failure(Error.Validation("Name", "Party name is required."));

        string? normalizedGst = request.GstNumber?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(normalizedGst))
        {
            if (normalizedGst.Length != 15 || !GstRegex.IsMatch(normalizedGst))
                return Result<PartyDetailDto>.Failure(Error.Validation("GstNumber", "Invalid GSTIN format. Standard 15-character format required (e.g., 27AABCU9603R1ZM)."));
        }

        string? normalizedPan = request.PanNumber?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(normalizedPan))
        {
            if (normalizedPan.Length != 10 || !PanRegex.IsMatch(normalizedPan))
                return Result<PartyDetailDto>.Failure(Error.Validation("PanNumber", "Invalid PAN format. Standard 10-character format required (e.g., AABCU9603R)."));
        }

        party.UpdateDetails(
            request.Name.Trim(),
            request.PartyType,
            request.BillingAddress?.Trim(),
            request.ShippingAddress?.Trim(),
            request.City?.Trim(),
            request.State?.Trim(),
            request.StateCode?.Trim(),
            request.PostalCode?.Trim(),
            string.IsNullOrWhiteSpace(request.Country) ? "IND" : request.Country.Trim().ToUpperInvariant());

        party.UpdateTaxIdentification(normalizedGst, normalizedPan);
        party.UpdateContact(request.Email, request.Phone, request.ContactPerson);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(party.Id, cancellationToken);
    }

    public async Task<Result<PartyDetailDto>> UpdateCreditTermsAsync(Guid id, UpdateCreditTermsRequest request, CancellationToken cancellationToken = default)
    {
        var party = await _dbContext.Parties.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (party == null)
            return Result<PartyDetailDto>.Failure(Error.NotFound("Party", $"Party with ID '{id}' was not found."));

        if (request.CreditLimit < 0)
            return Result<PartyDetailDto>.Failure(Error.Validation("CreditLimit", "Credit limit cannot be negative."));

        if (request.CreditDays < 0)
            return Result<PartyDetailDto>.Failure(Error.Validation("CreditDays", "Credit days cannot be negative."));

        party.UpdateCreditTerms(request.CreditLimit, request.CreditDays, request.CurrencyCode);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(party.Id, cancellationToken);
    }

    public async Task<Result> ToggleStatusAsync(Guid id, bool activate, CancellationToken cancellationToken = default)
    {
        var party = await _dbContext.Parties.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (party == null)
            return Result.Failure(Error.NotFound("Party", $"Party with ID '{id}' was not found."));

        if (activate) party.Activate();
        else party.Deactivate();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
