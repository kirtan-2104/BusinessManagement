using BusinessManagement.Modules.Retail.DTOs;
using BusinessManagement.Modules.Retail.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class PosController : ApiController
{
    private readonly IPosShiftService _shiftService;
    private readonly IPosCatalogService _catalogService;
    private readonly IPosTransactionService _transactionService;

    public PosController(
        IPosShiftService shiftService,
        IPosCatalogService catalogService,
        IPosTransactionService transactionService)
    {
        _shiftService = shiftService;
        _catalogService = catalogService;
        _transactionService = transactionService;
    }

    [HttpGet("registers")]
    public async Task<ActionResult<ApiResponse<List<PosRegisterDto>>>> GetRegisters([FromQuery] Guid? branchId, CancellationToken ct)
    {
        var registers = await _shiftService.GetRegistersAsync(branchId, ct);
        return OkResponse(registers);
    }

    [HttpPost("registers")]
    public async Task<ActionResult<ApiResponse<PosRegisterDto>>> CreateRegister([FromBody] CreatePosRegisterRequest request, CancellationToken ct)
    {
        var register = await _shiftService.CreateRegisterAsync(request, ct);
        return CreatedResponse($"/api/v1/pos/registers/{register.Id}", register);
    }

    [HttpPost("shifts/open")]
    public async Task<ActionResult<ApiResponse<PosShiftDto>>> OpenShift([FromBody] OpenShiftRequest request, CancellationToken ct)
    {
        var shift = await _shiftService.OpenShiftAsync(request, ct);
        return OkResponse(shift);
    }

    [HttpPost("shifts/close")]
    public async Task<ActionResult<ApiResponse<PosShiftDto>>> CloseShift([FromBody] CloseShiftRequest request, CancellationToken ct)
    {
        var shift = await _shiftService.CloseShiftAsync(request, ct);
        return OkResponse(shift);
    }

    [HttpGet("shifts/current/{registerId}")]
    public async Task<ActionResult<ApiResponse<PosShiftDto?>>> GetCurrentShift(Guid registerId, CancellationToken ct)
    {
        var shift = await _shiftService.GetActiveShiftForRegisterAsync(registerId, ct);
        return OkResponse(shift);
    }

    [HttpGet("shifts/recent")]
    public async Task<ActionResult<ApiResponse<List<PosShiftDto>>>> GetRecentShifts([FromQuery] Guid? registerId, [FromQuery] int limit = 20, CancellationToken ct = default)
    {
        var shifts = await _shiftService.GetRecentShiftsAsync(registerId, limit, ct);
        return OkResponse(shifts);
    }

    [HttpGet("shifts/{id}/z-report")]
    public async Task<ActionResult<ApiResponse<PosZReportDto>>> GetZReport(Guid id, CancellationToken ct)
    {
        var zReport = await _shiftService.GetZReportAsync(id, ct);
        return OkResponse(zReport);
    }

    [HttpGet("products/scan")]
    public async Task<ActionResult<ApiResponse<PosProductScanDto?>>> ScanProduct(
        [FromQuery] string barcodeOrCode,
        [FromQuery] Guid warehouseId,
        CancellationToken ct)
    {
        var product = await _catalogService.ScanProductAsync(barcodeOrCode, warehouseId, ct);
        return OkResponse(product);
    }

    [HttpGet("products/search")]
    public async Task<ActionResult<ApiResponse<List<PosProductScanDto>>>> SearchProducts(
        [FromQuery] string? query,
        [FromQuery] Guid warehouseId,
        [FromQuery] int limit = 20,
        CancellationToken ct = default)
    {
        var products = await _catalogService.SearchProductsAsync(query, warehouseId, limit, ct);
        return OkResponse(products);
    }

    [HttpGet("promotions")]
    public async Task<ActionResult<ApiResponse<List<PosPromotionDto>>>> GetActivePromotions(CancellationToken ct)
    {
        var promos = await _catalogService.GetActivePromotionsAsync(ct);
        return OkResponse(promos);
    }

    [HttpPost("promotions")]
    public async Task<ActionResult<ApiResponse<PosPromotionDto>>> CreatePromotion([FromBody] CreatePosPromotionRequest request, CancellationToken ct)
    {
        var promo = await _catalogService.CreatePromotionAsync(request, ct);
        return CreatedResponse($"/api/v1/pos/promotions/{promo.Id}", promo);
    }

    [HttpGet("loyalty")]
    public async Task<ActionResult<ApiResponse<CustomerLoyaltyDto?>>> GetLoyalty([FromQuery] string query, CancellationToken ct)
    {
        var loyalty = await _catalogService.GetCustomerLoyaltyAsync(query, ct);
        return OkResponse(loyalty);
    }

    public record EnrollLoyaltyRequest(Guid CustomerId, string CustomerName, string PhoneNumber, decimal InitialPoints = 0m);

    [HttpPost("loyalty/enroll")]
    public async Task<ActionResult<ApiResponse<CustomerLoyaltyDto>>> EnrollLoyalty([FromBody] EnrollLoyaltyRequest request, CancellationToken ct)
    {
        var loyalty = await _catalogService.EnrollCustomerLoyaltyAsync(request.CustomerId, request.CustomerName, request.PhoneNumber, request.InitialPoints, ct);
        return OkResponse(loyalty);
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<ApiResponse<PosTransactionDto>>> Checkout([FromBody] CheckoutRequest request, CancellationToken ct)
    {
        var transaction = await _transactionService.CheckoutAsync(request, ct);
        return OkResponse(transaction);
    }

    [HttpGet("transactions/{id}")]
    public async Task<ActionResult<ApiResponse<PosTransactionDto?>>> GetTransaction(Guid id, CancellationToken ct)
    {
        var transaction = await _transactionService.GetTransactionByIdAsync(id, ct);
        return OkResponse(transaction);
    }

    [HttpGet("transactions/receipt/{receiptNumber}")]
    public async Task<ActionResult<ApiResponse<PosTransactionDto?>>> GetTransactionByReceipt(string receiptNumber, CancellationToken ct)
    {
        var transaction = await _transactionService.GetTransactionByReceiptAsync(receiptNumber, ct);
        return OkResponse(transaction);
    }

    [HttpGet("shifts/{shiftId}/transactions")]
    public async Task<ActionResult<ApiResponse<List<PosTransactionDto>>>> GetShiftTransactions(Guid shiftId, CancellationToken ct)
    {
        var transactions = await _transactionService.GetShiftTransactionsAsync(shiftId, ct);
        return OkResponse(transactions);
    }

    [HttpPost("transactions/{id}/void")]
    public async Task<ActionResult<ApiResponse<PosTransactionDto>>> VoidTransaction(Guid id, [FromBody] VoidTransactionRequest request, CancellationToken ct)
    {
        var transaction = await _transactionService.VoidTransactionAsync(id, request, ct);
        return OkResponse(transaction);
    }
}
