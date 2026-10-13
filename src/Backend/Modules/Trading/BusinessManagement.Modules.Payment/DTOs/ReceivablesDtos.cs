namespace BusinessManagement.Modules.Payment.DTOs;

public record ReceivablesSummaryDto(
    decimal TotalReceivables,
    decimal TotalOverdue,
    int OverdueCustomersCount,
    int TotalCustomersWithBalance
);

public record CustomerAgingDto(
    Guid CustomerId,
    string CustomerName,
    string? CustomerCode,
    decimal TotalOutstanding,
    decimal CurrentDue,
    decimal Overdue1To30,
    decimal Overdue31To60,
    decimal Overdue61To90,
    decimal OverdueOver90,
    int OpenInvoicesCount,
    DateTime? EarliestDueDate
);

public record StatementTransactionDto(
    DateTime Date,
    string DocumentType,
    string DocumentNumber,
    string? ReferenceNumber,
    decimal DebitAmount,
    decimal CreditAmount,
    decimal RunningBalance,
    string? Notes
);

public record CustomerStatementDto(
    Guid CustomerId,
    string CustomerName,
    string? CustomerCode,
    DateTime FromDate,
    DateTime ToDate,
    decimal OpeningBalance,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal ClosingBalance,
    List<StatementTransactionDto> Transactions
);
