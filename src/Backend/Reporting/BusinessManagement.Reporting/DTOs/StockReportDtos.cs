namespace BusinessManagement.Reporting.DTOs;

public class StockValuationReportDto
{
    public int TotalUniqueProducts { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal TotalValuation { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public List<StockValuationItemDto> Items { get; set; } = [];
}

public class StockValuationItemDto
{
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string BaseUnit { get; set; } = "KG";
    public decimal CurrentStock { get; set; }
    public decimal AverageCost { get; set; }
    public decimal TotalValuation { get; set; }
    public decimal ReorderLevel { get; set; }
    public string Status { get; set; } = "Optimal"; // Optimal, LowStock, OutOfStock
}
