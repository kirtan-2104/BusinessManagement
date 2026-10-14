namespace BusinessManagement.Reporting.DTOs;

public class PurchaseReportDto
{
    public decimal GrossPurchases { get; set; }
    public decimal TotalDiscounts { get; set; }
    public decimal NetTaxablePurchases { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalBilled { get; set; }
    public int BillCount { get; set; }
    public decimal AverageBillValue { get; set; }
    public List<SupplierPurchaseSummaryDto> Suppliers { get; set; } = [];
}

public class SupplierPurchaseSummaryDto
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? SupplierGstNumber { get; set; }
    public int BillCount { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceDue { get; set; }
}
