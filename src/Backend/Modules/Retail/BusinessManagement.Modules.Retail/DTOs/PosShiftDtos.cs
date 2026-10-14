using BusinessManagement.Modules.Retail.Entities;

namespace BusinessManagement.Modules.Retail.DTOs;

public record OpenShiftRequest(
    Guid RegisterId,
    decimal OpeningCash,
    string? Notes = null
);

public record CloseShiftRequest(
    Guid ShiftId,
    decimal PhysicalCashCount,
    string? Notes = null
);

public record PosShiftDto(
    Guid Id,
    Guid RegisterId,
    string RegisterCode,
    string CashierUserId,
    string CashierName,
    decimal OpeningCash,
    decimal? ClosingCash,
    decimal ExpectedClosingCash,
    decimal CashDifference,
    decimal TotalSalesAmount,
    decimal TotalCashPayments,
    decimal TotalCardPayments,
    decimal TotalUpiPayments,
    decimal TotalLoyaltyRedeemed,
    decimal TotalStoreCreditPayments,
    int TotalTransactionsCount,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    ShiftStatus Status,
    string? Notes
);

public record PosZReportDto(
    Guid ShiftId,
    string RegisterCode,
    string CashierName,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    decimal OpeningCash,
    decimal ClosingCash,
    decimal ExpectedCash,
    decimal CashDifference,
    decimal TotalSales,
    decimal CashSales,
    decimal CardSales,
    decimal UpiSales,
    decimal LoyaltyRedeemed,
    decimal TotalTax,
    int TransactionCount,
    string? Notes
);
