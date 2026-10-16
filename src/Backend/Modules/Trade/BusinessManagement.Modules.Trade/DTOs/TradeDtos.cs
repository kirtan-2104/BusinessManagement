using BusinessManagement.Modules.Trade.Entities;

namespace BusinessManagement.Modules.Trade.DTOs;

// Letters of Credit
public record LetterOfCreditDto(
    Guid Id,
    string LCNumber,
    TradeDirection Direction,
    DateTime IssueDate,
    DateTime ExpiryDate,
    string IssuingBank,
    string AdvisingBank,
    Guid ApplicantPartyId,
    string ApplicantName,
    Guid BeneficiaryPartyId,
    string BeneficiaryName,
    string Currency,
    decimal Amount,
    decimal UtilizedAmount,
    decimal RemainingAmount,
    LetterOfCreditStatus Status,
    int TenorDays,
    bool IsRevolving,
    string? TermsAndConditions,
    DateTime CreatedUtc);

public record CreateLetterOfCreditRequest(
    string LCNumber,
    TradeDirection Direction,
    DateTime IssueDate,
    DateTime ExpiryDate,
    string IssuingBank,
    string AdvisingBank,
    Guid ApplicantPartyId,
    string ApplicantName,
    Guid BeneficiaryPartyId,
    string BeneficiaryName,
    string Currency,
    decimal Amount,
    int TenorDays,
    bool IsRevolving,
    string? TermsAndConditions);

public record UtilizeLetterOfCreditRequest(
    decimal DrawingAmount);

public record CancelLetterOfCreditRequest(
    string Reason);

// Customs Declarations
public record CustomsDeclarationDto(
    Guid Id,
    string DeclarationNumber,
    CustomsDeclarationType DeclarationType,
    DateTime FilingDate,
    string PortOfClearance,
    string HSCode,
    string GoodsDescription,
    string Currency,
    decimal AssessableValueForeignCurrency,
    decimal ExchangeRate,
    decimal AssessableValueLocalCurrency,
    decimal BasicCustomsDutyRate,
    decimal BasicCustomsDutyAmount,
    decimal SocialWelfareSurchargeRate,
    decimal SocialWelfareSurchargeAmount,
    decimal IGSTRate,
    decimal IGSTAmount,
    decimal AntiDumpingDutyAmount,
    decimal TotalDutyPayable,
    string? DutyPaymentReference,
    DateTime? DutyPaidDate,
    DateTime? ClearedDate,
    CustomsClearanceStatus Status,
    string? InspectorRemarks,
    Guid? ConsignmentId,
    DateTime CreatedUtc);

public record CreateCustomsDeclarationRequest(
    string DeclarationNumber,
    CustomsDeclarationType DeclarationType,
    DateTime FilingDate,
    string PortOfClearance,
    string HSCode,
    string GoodsDescription,
    string Currency,
    decimal AssessableValueForeignCurrency,
    decimal ExchangeRate,
    decimal BasicCustomsDutyRate,
    decimal SocialWelfareSurchargeRate,
    decimal IGSTRate,
    decimal AntiDumpingDutyAmount,
    Guid? ConsignmentId);

public record PayDutyRequest(
    string PaymentReference,
    DateTime PaidDate);

public record GrantCustomsClearanceRequest(
    string InspectorRemarks,
    DateTime ClearedDate);

// Shipping Consignments & Containers
public record ShippingContainerDto(
    Guid Id,
    Guid ShippingConsignmentId,
    string ContainerNumber,
    ContainerType Type,
    string SealNumber,
    decimal PayloadWeightKg,
    decimal TareWeightKg,
    ContainerStatus Status,
    string CurrentLocation,
    DateTime LastStatusUpdateUtc,
    string? StatusNotes);

public record ShippingConsignmentDto(
    Guid Id,
    string ConsignmentNumber,
    TradeDirection Direction,
    string BillOfLadingOrAWB,
    string CarrierName,
    string VesselOrFlightNumber,
    string PortOfLoading,
    string PortOfDischarge,
    DateTime EstimatedDepartureDate,
    DateTime? ActualDepartureDate,
    DateTime EstimatedArrivalDate,
    DateTime? ActualArrivalDate,
    Incoterm Incoterm,
    decimal GrossWeightKg,
    decimal VolumeCbm,
    Guid? LetterOfCreditId,
    Guid? CustomsDeclarationId,
    ConsignmentStatus Status,
    DateTime CreatedUtc,
    List<ShippingContainerDto> Containers);

public record CreateShippingConsignmentRequest(
    string ConsignmentNumber,
    TradeDirection Direction,
    string BillOfLadingOrAWB,
    string CarrierName,
    string VesselOrFlightNumber,
    string PortOfLoading,
    string PortOfDischarge,
    DateTime EstimatedDepartureDate,
    DateTime EstimatedArrivalDate,
    Incoterm Incoterm,
    decimal GrossWeightKg,
    decimal VolumeCbm,
    Guid? LetterOfCreditId,
    Guid? CustomsDeclarationId);

public record AddContainerRequest(
    string ContainerNumber,
    ContainerType Type,
    string SealNumber,
    decimal PayloadWeightKg,
    decimal TareWeightKg,
    string InitialLocation);

public record UpdateContainerStatusRequest(
    ContainerStatus Status,
    string CurrentLocation,
    string? Notes);

public record UpdateConsignmentDepartureRequest(
    DateTime ActualDepartureDate);

public record UpdateConsignmentArrivalRequest(
    DateTime ActualArrivalDate);

// Forex Hedging
public record ForexContractDto(
    Guid Id,
    string ContractReference,
    HedgingType Type,
    string BaseCurrency,
    string QuoteCurrency,
    decimal NotionalAmount,
    decimal ContractExchangeRate,
    DateTime ValueDate,
    decimal CurrentMarketSpotRate,
    decimal UnrealizedGainLoss,
    decimal RealizedGainLoss,
    bool IsSettled,
    DateTime? SettledDate,
    Guid? LetterOfCreditId,
    DateTime CreatedUtc);

public record CreateForexContractRequest(
    string ContractReference,
    HedgingType Type,
    string BaseCurrency,
    string QuoteCurrency,
    decimal NotionalAmount,
    decimal ContractExchangeRate,
    DateTime ValueDate,
    Guid? LetterOfCreditId);

public record RevalueForexContractRequest(
    decimal MarketSpotRate);

public record SettleForexContractRequest(
    decimal FinalSettlementRate,
    DateTime SettledDate);
