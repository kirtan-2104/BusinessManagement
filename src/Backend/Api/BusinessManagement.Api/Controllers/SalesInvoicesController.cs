using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/sales-invoices")]
public class SalesInvoicesController : ApiController
{
    private readonly ISalesInvoiceService _invoiceService;

    public SalesInvoicesController(ISalesInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpGet]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<List<SalesInvoiceDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<List<SalesInvoiceDto>>>> GetInvoices(
        [FromQuery] Guid? customerId,
        [FromQuery] SalesInvoiceStatus? status,
        CancellationToken ct = default)
    {
        var invoices = await _invoiceService.GetInvoicesAsync(customerId, status, ct);
        return OkResponse(invoices);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("SALES_VIEW")]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesInvoiceDto>>> GetInvoice(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoiceService.GetInvoiceByIdAsync(id, ct);
            return OkResponse(invoice);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesInvoiceDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
    }

    [HttpPost]
    [HasPermission("INVOICE_CREATE")]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<SalesInvoiceDto>>> CreateInvoice(
        [FromBody] CreateSalesInvoiceDto dto,
        CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoiceService.CreateInvoiceAsync(dto, ct);
            return CreatedResponse($"/api/v1/sales-invoices/{invoice.Id}", invoice);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SalesInvoiceDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesInvoiceDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/post")]
    [HasPermission("INVOICE_POST")]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesInvoiceDto>>> PostInvoice(
        Guid id,
        CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoiceService.PostInvoiceAsync(id, ct);
            return OkResponse(invoice);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesInvoiceDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesInvoiceDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission("INVOICE_CANCEL")]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SalesInvoiceDto>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SalesInvoiceDto>>> CancelInvoice(
        Guid id,
        [FromBody] CancelSalesInvoiceRequest request,
        CancellationToken ct = default)
    {
        try
        {
            var invoice = await _invoiceService.CancelInvoiceAsync(id, request.Reason, ct);
            return OkResponse(invoice);
        }
        catch (KeyNotFoundException ex)
        {
            return FailResponse<SalesInvoiceDto>("NOT_FOUND", ex.Message, StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return FailResponse<SalesInvoiceDto>("VALIDATION_ERROR", ex.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException ex)
        {
            return FailResponse<SalesInvoiceDto>("OPERATION_INVALID", ex.Message, StatusCodes.Status400BadRequest);
        }
    }
}

public record CancelSalesInvoiceRequest(string Reason);
