namespace BusinessManagement.Reporting.DTOs;

public class SalesReportDto
{
    public decimal GrossSales { get; set; }
    public decimal TotalDiscounts { get; set; }
    public decimal NetTaxableSales { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalInvoiced { get; set; }
    public int InvoiceCount { get; set; }
    public decimal AverageOrderValue { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal EstimatedGrossProfit { get; set; }
    public decimal EstimatedMarginPercent { get; set; }
    public List<CustomerSalesSummaryDto> Customers { get; set; } = [];
    public List<ProductSalesSummaryDto> Products { get; set; } = [];
}

public class CustomerSalesSummaryDto
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerGstNumber { get; set; }
    public int InvoicesCount { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingBalance { get; set; }
}

public class ProductSalesSummaryDto
{
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantitySold { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public decimal TotalTaxableAmount { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalSalesAmount { get; set; }
}
