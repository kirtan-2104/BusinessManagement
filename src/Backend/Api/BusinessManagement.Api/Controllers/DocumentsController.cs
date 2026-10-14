using BusinessManagement.Api.Authorization;
using BusinessManagement.Modules.Purchase.Services;
using BusinessManagement.Modules.Sales.Services;
using BusinessManagement.Platform.Documents.DTOs;
using BusinessManagement.Platform.Documents.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
[Route("api/v1/documents")]
public class DocumentsController : ApiController
{
    private readonly IDocumentAttachmentService _attachmentService;
    private readonly IPdfGenerationService _pdfService;
    private readonly ISalesInvoiceService _salesInvoiceService;
    private readonly IPurchaseBillService _purchaseBillService;
    private readonly ITenantContext _tenantContext;

    public DocumentsController(
        IDocumentAttachmentService attachmentService,
        IPdfGenerationService pdfService,
        ISalesInvoiceService salesInvoiceService,
        IPurchaseBillService purchaseBillService,
        ITenantContext tenantContext)
    {
        _attachmentService = attachmentService;
        _pdfService = pdfService;
        _salesInvoiceService = salesInvoiceService;
        _purchaseBillService = purchaseBillService;
        _tenantContext = tenantContext;
    }

    [HttpPost("attachments")]
    [ProducesResponseType(typeof(ApiResponse<DocumentAttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DocumentAttachmentDto>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<DocumentAttachmentDto>>> UploadAttachment(
        [FromForm] IFormFile? file,
        [FromForm] string? entityName,
        [FromForm] string? entityId,
        CancellationToken ct = default)
    {
        if (file == null || file.Length == 0)
        {
            return FailResponse<DocumentAttachmentDto>("FILE_EMPTY", "File cannot be null or empty.", StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(entityName) || string.IsNullOrWhiteSpace(entityId))
        {
            return FailResponse<DocumentAttachmentDto>("INVALID_REQUEST", "EntityName and EntityId are required.", StatusCodes.Status400BadRequest);
        }

        using var stream = file.OpenReadStream();
        var result = await _attachmentService.UploadAttachmentAsync(
            entityName,
            entityId,
            file.FileName,
            file.ContentType,
            stream,
            ct);

        return OkResponse(result);
    }

    [HttpGet("attachments/{entityName}/{entityId}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DocumentAttachmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentAttachmentDto>>>> GetAttachments(
        string entityName,
        string entityId,
        CancellationToken ct = default)
    {
        var result = await _attachmentService.GetAttachmentsForEntityAsync(entityName, entityId, ct);
        return OkResponse(result);
    }

    [HttpGet("attachments/{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAttachment(
        Guid id,
        CancellationToken ct = default)
    {
        var file = await _attachmentService.GetAttachmentFileAsync(id, ct);
        if (file == null)
        {
            return NotFound(ApiResponse<string>.Fail("NOT_FOUND", "Attachment not found."));
        }

        return File(file.Value.Stream, file.Value.ContentType, file.Value.FileName);
    }

    [HttpDelete("attachments/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteAttachment(
        Guid id,
        CancellationToken ct = default)
    {
        var success = await _attachmentService.DeleteAttachmentAsync(id, ct);
        if (!success)
        {
            return FailResponse<bool>("NOT_FOUND", "Attachment not found.", StatusCodes.Status404NotFound);
        }

        return OkResponse(true);
    }

    [HttpGet("invoices/{invoiceId:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvoicePdf(
        Guid invoiceId,
        CancellationToken ct = default)
    {
        try
        {
            var invoice = await _salesInvoiceService.GetInvoiceByIdAsync(invoiceId, ct);

            var pdfRequest = new InvoicePdfRequestDto
            {
                CompanyName = _tenantContext.TenantName ?? "ACME Business Enterprises",
                CompanyGstin = "29AAAAA0000A1Z5",
                CompanyAddress = "Industrial Growth Area, Phase II",
                CompanyState = "Karnataka (29)",
                InvoiceNumber = invoice.InvoiceNumber,
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                CustomerName = invoice.CustomerName ?? "Cash Customer",
                CustomerGstin = invoice.CustomerGstNumber ?? "UNREGISTERED",
                PlaceOfSupply = invoice.PlaceOfSupplyStateCode,
                IsInterState = invoice.IsInterState,
                Subtotal = invoice.SubTotal,
                CgstAmount = invoice.CgstAmount,
                SgstAmount = invoice.SgstAmount,
                IgstAmount = invoice.IgstAmount,
                TotalAmount = invoice.TotalAmount,
                Currency = invoice.Currency,
                Notes = invoice.Notes,
                Items = invoice.Items.Select((item, idx) => new InvoicePdfLineItemDto
                {
                    LineNumber = idx + 1,
                    Description = item.ProductName ?? item.ProductCode ?? "Product",
                    HsnCode = item.HsnCode ?? "8471",
                    Quantity = item.Quantity,
                    UnitCode = item.UnitCode,
                    UnitPrice = item.UnitPrice,
                    DiscountPercent = item.DiscountPercent,
                    TaxPercent = item.TaxPercent,
                    TaxableAmount = item.TaxableAmount,
                    TaxAmount = item.CgstAmount + item.SgstAmount + item.IgstAmount,
                    LineTotal = item.LineTotal
                }).ToList()
            };

            var pdfBytes = _pdfService.GenerateInvoicePdf(pdfRequest);
            return File(pdfBytes, "application/pdf", $"Invoice_{invoice.InvoiceNumber}.pdf");
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<string>.Fail("NOT_FOUND", ex.Message));
        }
    }

    [HttpGet("bills/{billId:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBillPdf(
        Guid billId,
        CancellationToken ct = default)
    {
        try
        {
            var bill = await _purchaseBillService.GetBillByIdAsync(billId, ct);

            var pdfRequest = new InvoicePdfRequestDto
            {
                CompanyName = bill.SupplierName ?? "Supplier",
                CompanyGstin = "29SUPPL0000B1Z8",
                CompanyAddress = "Vendor Logistics Park",
                CompanyState = "Karnataka (29)",
                InvoiceNumber = bill.BillNumber,
                InvoiceDate = bill.BillDate,
                DueDate = bill.DueDate,
                CustomerName = _tenantContext.TenantName ?? "ACME Business Enterprises",
                CustomerGstin = "29AAAAA0000A1Z5",
                PlaceOfSupply = "29",
                IsInterState = bill.IgstAmount > 0,
                Subtotal = bill.SubTotal,
                CgstAmount = bill.CgstAmount,
                SgstAmount = bill.SgstAmount,
                IgstAmount = bill.IgstAmount,
                TotalAmount = bill.TotalAmount,
                Currency = bill.Currency,
                Notes = bill.Notes,
                Items = bill.Items.Select((item, idx) => new InvoicePdfLineItemDto
                {
                    LineNumber = idx + 1,
                    Description = item.ProductName ?? item.ProductCode ?? "Item",
                    HsnCode = "8471",
                    Quantity = item.Quantity,
                    UnitCode = item.UnitCode,
                    UnitPrice = item.UnitPrice,
                    DiscountPercent = item.DiscountPercent,
                    TaxPercent = item.TaxPercent,
                    TaxableAmount = item.LineTotalBeforeTax,
                    TaxAmount = item.TotalTaxAmount,
                    LineTotal = item.LineTotal
                }).ToList()
            };

            var pdfBytes = _pdfService.GenerateInvoicePdf(pdfRequest);
            return File(pdfBytes, "application/pdf", $"Bill_{bill.BillNumber}.pdf");
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<string>.Fail("NOT_FOUND", ex.Message));
        }
    }
}
