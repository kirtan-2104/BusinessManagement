namespace BusinessManagement.Reporting.DTOs;

public class ConsolidatedAgingReportDto
{
    public AgingSummaryDto Receivables { get; set; } = new();
    public AgingSummaryDto Payables { get; set; } = new();
    public DateTime AsOfDate { get; set; } = DateTime.UtcNow;
}

public class AgingSummaryDto
{
    public decimal TotalOutstanding { get; set; }
    public decimal Current { get; set; }
    public decimal Days1To30 { get; set; }
    public decimal Days31To60 { get; set; }
    public decimal Days61To90 { get; set; }
    public decimal Days90Plus { get; set; }
    public List<PartyAgingDto> Breakdown { get; set; } = [];
}

public class PartyAgingDto
{
    public Guid PartyId { get; set; }
    public string PartyCode { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public decimal TotalOutstanding { get; set; }
    public decimal Current { get; set; }
    public decimal Days1To30 { get; set; }
    public decimal Days31To60 { get; set; }
    public decimal Days61To90 { get; set; }
    public decimal Days90Plus { get; set; }
    public List<AgingInvoiceDto> Invoices { get; set; } = [];
}

public class AgingInvoiceDto
{
    public Guid DocumentId { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public DateTime DocumentDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public int DaysPastDue { get; set; }
    public string AgingBucket { get; set; } = "Current"; // Current, 1-30, 31-60, 61-90, 90+
}
