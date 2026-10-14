namespace BusinessManagement.Mobile.Models;

public class ProductLookupItem
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string? HsnCode { get; set; }
    public string BaseUnitCode { get; set; } = "PCS";
    public decimal SellingPrice { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal GstRatePercent { get; set; } = 18m;
    public bool IsActive { get; set; }
}

public class StockItemDto
{
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public decimal QuantityOnHand { get; set; }
    public string UnitCode { get; set; } = "PCS";
    public decimal ReorderLevel { get; set; }
    public bool IsLowStock => QuantityOnHand <= ReorderLevel;
}
