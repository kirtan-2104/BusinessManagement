namespace BusinessManagement.Reporting.DTOs;

public class OwnerDashboardDto
{
    public KpiSummaryDto Kpis { get; set; } = new();
    public List<MonthlyTrendDto> MonthlyTrends { get; set; } = [];
    public List<TopProductDto> TopProducts { get; set; } = [];
    public List<TopCustomerDto> TopCustomers { get; set; } = [];
    public List<LowStockAlertDto> LowStockAlerts { get; set; } = [];
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string Period { get; set; } = "30d";
}

public class KpiSummaryDto
{
    public decimal TotalRevenue { get; set; }
    public decimal TotalPurchases { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal GrossProfitMarginPercent { get; set; }
    public decimal StockValuation { get; set; }
    public decimal TotalReceivables { get; set; }
    public decimal OverdueReceivables { get; set; }
    public decimal TotalPayables { get; set; }
    public decimal OverduePayables { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetCashFlow { get; set; }
}

public class MonthlyTrendDto
{
    public string Month { get; set; } = string.Empty;
    public int Year { get; set; }
    public int MonthNumber { get; set; }
    public decimal SalesRevenue { get; set; }
    public decimal PurchaseSpend { get; set; }
    public decimal OperatingExpenses { get; set; }
    public decimal NetProfit { get; set; }
}

public class TopProductDto
{
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantitySold { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class TopCustomerDto
{
    public Guid CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int InvoicesCount { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal OutstandingBalance { get; set; }
}

public class LowStockAlertDto
{
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string UnitCode { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal Shortage { get; set; }
}
