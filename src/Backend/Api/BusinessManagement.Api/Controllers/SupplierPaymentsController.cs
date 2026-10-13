using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/supplier-payments")]
public class SupplierPaymentsController : ApiController
{
    private readonly IPaymentService _paymentService;

    public SupplierPaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    [HasPermission("PAYMENT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SupplierPaymentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierPaymentDto>>>> GetPayments(
        [FromQuery] Guid? supplierId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _paymentService.GetPaymentsAsync(supplierId, page, pageSize, cancellationToken);
        return PagedResponse(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PAYMENT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SupplierPaymentDto>>> GetPayment(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payment = await _paymentService.GetPaymentByIdAsync(id, cancellationToken);
            return OkResponse(payment);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SupplierPaymentDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("PAYMENT_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<SupplierPaymentDto>>> CreatePayment(
        [FromBody] CreateSupplierPaymentDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payment = await _paymentService.CreateSupplierPaymentAsync(dto, cancellationToken);
            return CreatedResponse($"/api/v1/supplier-payments/{payment.Id}", payment);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SupplierPaymentDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SupplierPaymentDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/reverse")]
    [HasPermission("PAYMENT_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SupplierPaymentDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SupplierPaymentDto>>> ReversePayment(
        Guid id,
        [FromBody] ReverseSupplierPaymentDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payment = await _paymentService.ReverseSupplierPaymentAsync(id, dto.Reason, cancellationToken);
            return OkResponse(payment);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SupplierPaymentDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SupplierPaymentDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SupplierPaymentDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
