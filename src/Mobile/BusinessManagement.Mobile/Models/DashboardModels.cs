namespace BusinessManagement.Mobile.Models;

public class MobileDashboardDto
{
    public MobileKpiSummary Kpis { get; set; } = new();
    public List<MobileLowStockAlert> LowStockAlerts { get; set; } = new();
}

public class MobileKpiSummary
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

public class MobileLowStockAlert
{
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantityOnHand { get; set; }
    public decimal ReorderLevel { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public decimal Deficit => Math.Max(0, ReorderLevel - QuantityOnHand);
}
