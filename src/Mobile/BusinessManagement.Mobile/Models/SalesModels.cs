namespace BusinessManagement.Mobile.Models;

public class CustomerLookupItem
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? StateCode { get; set; }
    public string? GstNumber { get; set; }
    public decimal CreditLimit { get; set; }
}

public class SaleOrderItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal OrderedQty { get; set; }
    public string UnitCode { get; set; } = "PCS";
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal TaxPercent { get; set; }

    public decimal LineSubtotal => OrderedQty * UnitPrice * (1m - (DiscountPercent / 100m));
    public decimal LineTax => LineSubtotal * (TaxPercent / 100m);
    public decimal LineTotal => LineSubtotal + LineTax;
}

public class CreateSaleOrderDto
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public string Currency { get; set; } = "INR";
    public string? Notes { get; set; }
    public List<SaleOrderItemDto> Items { get; set; } = new();
}

public class SalesOrderResultDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string StatusName { get; set; } = string.Empty;
}
