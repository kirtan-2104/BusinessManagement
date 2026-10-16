using BusinessManagement.Modules.Trade.DTOs;
using BusinessManagement.Modules.Trade.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class TradeController : ApiController
{
    private readonly ILetterOfCreditService _lcService;
    private readonly ICustomsClearanceService _customsService;
    private readonly IShippingAndContainerService _shippingService;
    private readonly IForexHedgingService _forexService;

    public TradeController(
        ILetterOfCreditService lcService,
        ICustomsClearanceService customsService,
        IShippingAndContainerService shippingService,
        IForexHedgingService forexService)
    {
        _lcService = lcService;
        _customsService = customsService;
        _shippingService = shippingService;
        _forexService = forexService;
    }

    // --- Letters of Credit ---
    [HttpGet("trade/letters-of-credit")]
    public async Task<ActionResult<ApiResponse<List<LetterOfCreditDto>>>> GetLettersOfCredit(CancellationToken ct)
    {
        var result = await _lcService.GetAllAsync(ct);
        return OkResponse(result);
    }

    [HttpGet("trade/letters-of-credit/{id}")]
    public async Task<ActionResult<ApiResponse<LetterOfCreditDto>>> GetLetterOfCredit(Guid id, CancellationToken ct)
    {
        var result = await _lcService.GetByIdAsync(id, ct);
        if (result == null) return FailResponse<LetterOfCreditDto>("NOT_FOUND", $"Letter of credit {id} not found", 404);
        return OkResponse(result);
    }

    [HttpPost("trade/letters-of-credit")]
    public async Task<ActionResult<ApiResponse<LetterOfCreditDto>>> CreateLetterOfCredit([FromBody] CreateLetterOfCreditRequest request, CancellationToken ct)
    {
        var result = await _lcService.CreateAsync(request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/letters-of-credit/{id}/issue")]
    public async Task<ActionResult<ApiResponse<LetterOfCreditDto>>> IssueLetterOfCredit(Guid id, CancellationToken ct)
    {
        var result = await _lcService.IssueAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/letters-of-credit/{id}/utilize")]
    public async Task<ActionResult<ApiResponse<LetterOfCreditDto>>> UtilizeLetterOfCredit(Guid id, [FromBody] UtilizeLetterOfCreditRequest request, CancellationToken ct)
    {
        var result = await _lcService.UtilizeAsync(id, request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/letters-of-credit/{id}/settle")]
    public async Task<ActionResult<ApiResponse<LetterOfCreditDto>>> SettleLetterOfCredit(Guid id, CancellationToken ct)
    {
        var result = await _lcService.SettleAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/letters-of-credit/{id}/cancel")]
    public async Task<ActionResult<ApiResponse<LetterOfCreditDto>>> CancelLetterOfCredit(Guid id, [FromBody] CancelLetterOfCreditRequest request, CancellationToken ct)
    {
        var result = await _lcService.CancelAsync(id, request, ct);
        return OkResponse(result);
    }

    // --- Customs Declarations ---
    [HttpGet("trade/customs-declarations")]
    public async Task<ActionResult<ApiResponse<List<CustomsDeclarationDto>>>> GetCustomsDeclarations(CancellationToken ct)
    {
        var result = await _customsService.GetAllAsync(ct);
        return OkResponse(result);
    }

    [HttpGet("trade/customs-declarations/{id}")]
    public async Task<ActionResult<ApiResponse<CustomsDeclarationDto>>> GetCustomsDeclaration(Guid id, CancellationToken ct)
    {
        var result = await _customsService.GetByIdAsync(id, ct);
        if (result == null) return FailResponse<CustomsDeclarationDto>("NOT_FOUND", $"Customs declaration {id} not found", 404);
        return OkResponse(result);
    }

    [HttpPost("trade/customs-declarations")]
    public async Task<ActionResult<ApiResponse<CustomsDeclarationDto>>> CreateCustomsDeclaration([FromBody] CreateCustomsDeclarationRequest request, CancellationToken ct)
    {
        var result = await _customsService.CreateAsync(request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/customs-declarations/{id}/pay-duty")]
    public async Task<ActionResult<ApiResponse<CustomsDeclarationDto>>> PayCustomsDuty(Guid id, [FromBody] PayDutyRequest request, CancellationToken ct)
    {
        var result = await _customsService.PayDutyAsync(id, request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/customs-declarations/{id}/grant-clearance")]
    public async Task<ActionResult<ApiResponse<CustomsDeclarationDto>>> GrantCustomsClearance(Guid id, [FromBody] GrantCustomsClearanceRequest request, CancellationToken ct)
    {
        var result = await _customsService.GrantClearanceAsync(id, request, ct);
        return OkResponse(result);
    }

    // --- Shipping Consignments ---
    [HttpGet("trade/consignments")]
    public async Task<ActionResult<ApiResponse<List<ShippingConsignmentDto>>>> GetConsignments(CancellationToken ct)
    {
        var result = await _shippingService.GetAllConsignmentsAsync(ct);
        return OkResponse(result);
    }

    [HttpGet("trade/consignments/{id}")]
    public async Task<ActionResult<ApiResponse<ShippingConsignmentDto>>> GetConsignment(Guid id, CancellationToken ct)
    {
        var result = await _shippingService.GetConsignmentByIdAsync(id, ct);
        if (result == null) return FailResponse<ShippingConsignmentDto>("NOT_FOUND", $"Shipping consignment {id} not found", 404);
        return OkResponse(result);
    }

    [HttpPost("trade/consignments")]
    public async Task<ActionResult<ApiResponse<ShippingConsignmentDto>>> CreateConsignment([FromBody] CreateShippingConsignmentRequest request, CancellationToken ct)
    {
        var result = await _shippingService.CreateConsignmentAsync(request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/consignments/{id}/depart")]
    public async Task<ActionResult<ApiResponse<ShippingConsignmentDto>>> MarkDeparted(Guid id, [FromBody] UpdateConsignmentDepartureRequest request, CancellationToken ct)
    {
        var result = await _shippingService.MarkDepartedAsync(id, request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/consignments/{id}/arrive")]
    public async Task<ActionResult<ApiResponse<ShippingConsignmentDto>>> MarkArrived(Guid id, [FromBody] UpdateConsignmentArrivalRequest request, CancellationToken ct)
    {
        var result = await _shippingService.MarkArrivedAsync(id, request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/consignments/{id}/deliver")]
    public async Task<ActionResult<ApiResponse<ShippingConsignmentDto>>> MarkDelivered(Guid id, CancellationToken ct)
    {
        var result = await _shippingService.MarkDeliveredAsync(id, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/consignments/{id}/containers")]
    public async Task<ActionResult<ApiResponse<ShippingContainerDto>>> AddContainer(Guid id, [FromBody] AddContainerRequest request, CancellationToken ct)
    {
        var result = await _shippingService.AddContainerAsync(id, request, ct);
        return OkResponse(result);
    }

    [HttpPatch("trade/containers/{id}/status")]
    public async Task<ActionResult<ApiResponse<ShippingContainerDto>>> UpdateContainerStatus(Guid id, [FromBody] UpdateContainerStatusRequest request, CancellationToken ct)
    {
        var result = await _shippingService.UpdateContainerStatusAsync(id, request, ct);
        return OkResponse(result);
    }

    // --- Forex Hedging ---
    [HttpGet("trade/forex-contracts")]
    public async Task<ActionResult<ApiResponse<List<ForexContractDto>>>> GetForexContracts(CancellationToken ct)
    {
        var result = await _forexService.GetAllAsync(ct);
        return OkResponse(result);
    }

    [HttpGet("trade/forex-contracts/{id}")]
    public async Task<ActionResult<ApiResponse<ForexContractDto>>> GetForexContract(Guid id, CancellationToken ct)
    {
        var result = await _forexService.GetByIdAsync(id, ct);
        if (result == null) return FailResponse<ForexContractDto>("NOT_FOUND", $"Forex contract {id} not found", 404);
        return OkResponse(result);
    }

    [HttpPost("trade/forex-contracts")]
    public async Task<ActionResult<ApiResponse<ForexContractDto>>> CreateForexContract([FromBody] CreateForexContractRequest request, CancellationToken ct)
    {
        var result = await _forexService.CreateAsync(request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/forex-contracts/{id}/revalue")]
    public async Task<ActionResult<ApiResponse<ForexContractDto>>> RevalueForexContract(Guid id, [FromBody] RevalueForexContractRequest request, CancellationToken ct)
    {
        var result = await _forexService.RevalueAsync(id, request, ct);
        return OkResponse(result);
    }

    [HttpPost("trade/forex-contracts/{id}/settle")]
    public async Task<ActionResult<ApiResponse<ForexContractDto>>> SettleForexContract(Guid id, [FromBody] SettleForexContractRequest request, CancellationToken ct)
    {
        var result = await _forexService.SettleAsync(id, request, ct);
        return OkResponse(result);
    }
}
