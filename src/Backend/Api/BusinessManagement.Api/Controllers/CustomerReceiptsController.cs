using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Payment.DTOs;
using BusinessManagement.Modules.Payment.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/customer-receipts")]
public class CustomerReceiptsController : ApiController
{
    private readonly ICustomerReceiptService _receiptService;

    public CustomerReceiptsController(ICustomerReceiptService receiptService)
    {
        _receiptService = receiptService;
    }

    [HttpGet]
    [HasPermission("PAYMENT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<CustomerReceiptDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<CustomerReceiptDto>>>> GetReceipts(
        [FromQuery] Guid? customerId,
        CancellationToken ct = default)
    {
        var receipts = await _receiptService.GetReceiptsAsync(customerId, ct);
        return OkResponse(receipts);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("PAYMENT_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CustomerReceiptDto>>> GetReceipt(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var receipt = await _receiptService.GetReceiptByIdAsync(id, ct);
            return OkResponse(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<CustomerReceiptDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("PAYMENT_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<CustomerReceiptDto>>> CreateReceipt(
        [FromBody] CreateCustomerReceiptDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var receipt = await _receiptService.CreateCustomerReceiptAsync(dto, ct);
            return CreatedResponse($"/api/v1/customer-receipts/{receipt.Id}", receipt);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<CustomerReceiptDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<CustomerReceiptDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/reverse")]
    [HasPermission("PAYMENT_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<CustomerReceiptDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CustomerReceiptDto>>> ReverseReceipt(
        Guid id,
        [FromBody] ReverseCustomerReceiptDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var receipt = await _receiptService.ReverseReceiptAsync(id, dto.Reason, ct);
            return OkResponse(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<CustomerReceiptDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<CustomerReceiptDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<CustomerReceiptDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}
