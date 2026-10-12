using BusinessManagement.Modules.MasterData.Entities;

namespace BusinessManagement.Modules.MasterData.DTOs;

public record PartyDto(
    Guid Id,
    string Code,
    string Name,
    PartyType PartyType,
    string? GstNumber,
    string? PanNumber,
    string? Email,
    string? Phone,
    string? ContactPerson,
    string? City,
    string? State,
    string? StateCode,
    string Country,
    decimal CreditLimit,
    string CreditLimitCurrency,
    int CreditDays,
    bool IsActive,
    DateTime CreatedAt);

public record PartyDetailDto(
    Guid Id,
    string Code,
    string Name,
    PartyType PartyType,
    string? GstNumber,
    string? PanNumber,
    string? Email,
    string? Phone,
    string? ContactPerson,
    string? BillingAddress,
    string? ShippingAddress,
    string? City,
    string? State,
    string? StateCode,
    string? PostalCode,
    string Country,
    decimal CreditLimit,
    string CreditLimitCurrency,
    int CreditDays,
    bool IsActive,
    DateTime CreatedAt,
    string CreatedBy);

public record PartyFilter(
    string? Search = null,
    PartyType? PartyType = null,
    string? StateCode = null,
    bool? IsActive = null);

public record CreatePartyRequest(
    string Code,
    string Name,
    PartyType PartyType,
    string? GstNumber = null,
    string? PanNumber = null,
    string? Email = null,
    string? Phone = null,
    string? ContactPerson = null,
    string? BillingAddress = null,
    string? ShippingAddress = null,
    string? City = null,
    string? State = null,
    string? StateCode = null,
    string? PostalCode = null,
    string Country = "IND",
    decimal CreditLimit = 0m,
    int CreditDays = 0,
    string CurrencyCode = "INR");

public record UpdatePartyRequest(
    string Name,
    PartyType PartyType,
    string? GstNumber,
    string? PanNumber,
    string? Email,
    string? Phone,
    string? ContactPerson,
    string? BillingAddress,
    string? ShippingAddress,
    string? City,
    string? State,
    string? StateCode,
    string? PostalCode,
    string Country = "IND");

public record UpdateCreditTermsRequest(
    decimal CreditLimit,
    int CreditDays,
    string? CurrencyCode = null);
