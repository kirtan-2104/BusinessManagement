using BusinessManagement.Api.Authorization;
using BusinessManagement.Reporting.DTOs;
using BusinessManagement.Reporting.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/reports")]
public class ReportsController : ApiController
{
    private readonly IOwnerDashboardService _dashboardService;
    private readonly IStockReportService _stockReportService;
    private readonly ISalesReportService _salesReportService;
    private readonly IPurchaseReportService _purchaseReportService;
    private readonly IAgingReportService _agingReportService;
    private readonly ITaxReportService _taxReportService;

    public ReportsController(
        IOwnerDashboardService dashboardService,
        IStockReportService stockReportService,
        ISalesReportService salesReportService,
        IPurchaseReportService purchaseReportService,
        IAgingReportService agingReportService,
        ITaxReportService taxReportService)
    {
        _dashboardService = dashboardService;
        _stockReportService = stockReportService;
        _salesReportService = salesReportService;
        _purchaseReportService = purchaseReportService;
        _agingReportService = agingReportService;
        _taxReportService = taxReportService;
    }

    [HttpGet("owner-dashboard")]
    [HasPermission("REPORT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<OwnerDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<OwnerDashboardDto>>> GetOwnerDashboard(
        [FromQuery] string period = "30d",
        [FromQuery] Guid? branchId = null,
        CancellationToken ct = default)
    {
        var dashboard = await _dashboardService.GetDashboardAsync(period, branchId, ct);
        return OkResponse(dashboard);
    }

    [HttpGet("stock-valuation")]
    [HasPermission("REPORT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<StockValuationReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StockValuationReportDto>>> GetStockValuation(
        [FromQuery] Guid? warehouseId = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] bool lowStockOnly = false,
        CancellationToken ct = default)
    {
        var report = await _stockReportService.GetStockValuationReportAsync(warehouseId, categoryId, lowStockOnly, ct);
        return OkResponse(report);
    }

    [HttpGet("sales")]
    [HasPermission("REPORT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<SalesReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<SalesReportDto>>> GetSalesReport(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? customerId = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken ct = default)
    {
        var report = await _salesReportService.GetSalesReportAsync(fromDate, toDate, customerId, branchId, ct);
        return OkResponse(report);
    }

    [HttpGet("purchases")]
    [HasPermission("REPORT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PurchaseReportDto>>> GetPurchaseReport(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? supplierId = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken ct = default)
    {
        var report = await _purchaseReportService.GetPurchaseReportAsync(fromDate, toDate, supplierId, branchId, ct);
        return OkResponse(report);
    }

    [HttpGet("aging")]
    [HasPermission("REPORT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<ConsolidatedAgingReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ConsolidatedAgingReportDto>>> GetAgingReport(
        [FromQuery] string type = "All",
        [FromQuery] DateTime? asOfDate = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken ct = default)
    {
        var report = await _agingReportService.GetAgingReportAsync(type, asOfDate, branchId, ct);
        return OkResponse(report);
    }

    [HttpGet("tax-summary")]
    [HasPermission("REPORT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<StatutoryTaxReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StatutoryTaxReportDto>>> GetTaxSummaryReport(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken ct = default)
    {
        var report = await _taxReportService.GetStatutoryTaxReportAsync(fromDate, toDate, branchId, ct);
        return OkResponse(report);
    }
}
