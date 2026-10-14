using BusinessManagement.Platform.Documents.DTOs;

namespace BusinessManagement.Platform.Documents.Services;

public interface IPdfGenerationService
{
    byte[] GenerateInvoicePdf(InvoicePdfRequestDto invoice);
}
