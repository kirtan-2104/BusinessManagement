namespace BusinessManagement.Modules.Payment.DTOs;

public record PayablesSummaryDto(
    decimal TotalPayables,
    decimal TotalOverdue,
    int OverdueSuppliersCount,
    int TotalSuppliersWithBalance
);

public record SupplierAgingDto(
    Guid SupplierId,
    string SupplierName,
    string? SupplierCode,
    decimal TotalOutstanding,
    decimal CurrentDue,
    decimal Overdue1To30,
    decimal Overdue31To60,
    decimal Overdue61To90,
    decimal OverdueOver90,
    int OpenBillsCount,
    DateTime? EarliestDueDate
);

public record SupplierStatementDto(
    Guid SupplierId,
    string SupplierName,
    string? SupplierCode,
    DateTime FromDate,
    DateTime ToDate,
    decimal OpeningBalance,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal ClosingBalance,
    List<StatementTransactionDto> Transactions
);
