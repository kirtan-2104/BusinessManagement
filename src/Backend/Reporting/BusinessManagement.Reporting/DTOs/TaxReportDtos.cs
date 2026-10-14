namespace BusinessManagement.Reporting.DTOs;

public class StatutoryTaxReportDto
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public decimal TotalTaxableOutward { get; set; }
    public decimal TotalOutputCgst { get; set; }
    public decimal TotalOutputSgst { get; set; }
    public decimal TotalOutputIgst { get; set; }
    public decimal TotalOutputTax { get; set; }

    public decimal TotalTaxableInward { get; set; }
    public decimal TotalInputCgst { get; set; }
    public decimal TotalInputSgst { get; set; }
    public decimal TotalInputIgst { get; set; }
    public decimal TotalInputTax { get; set; }

    public decimal NetCgstPayable { get; set; }
    public decimal NetSgstPayable { get; set; }
    public decimal NetIgstPayable { get; set; }
    public decimal NetTotalTaxPayable { get; set; }

    public List<HsnTaxReportItemDto> OutwardHsnBreakdown { get; set; } = [];
    public List<HsnTaxReportItemDto> InwardHsnBreakdown { get; set; } = [];
}

public class HsnTaxReportItemDto
{
    public string HsnCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public decimal TotalTaxableValue { get; set; }
    public decimal CgstRate { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstRate { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstRate { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTaxAmount { get; set; }
}
