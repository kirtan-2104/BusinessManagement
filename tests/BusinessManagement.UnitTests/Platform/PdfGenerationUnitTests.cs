using System.Text;
using BusinessManagement.Platform.Documents.DTOs;
using BusinessManagement.Platform.Documents.Services;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class PdfGenerationUnitTests
{
    private readonly PdfGenerationService _service = new();

    [Fact]
    public void GenerateInvoicePdf_ValidInvoice_ReturnsStandardPdfBytes()
    {
        // Arrange
        var request = new InvoicePdfRequestDto
        {
            CompanyName = "Global Distributors Ltd",
            CompanyAddress = "45 Industrial Corridor, Bengaluru",
            CompanyGstin = "29AAAAA0000A1Z5",
            CompanyState = "Karnataka",
            InvoiceNumber = "INV-2026-0001",
            InvoiceDate = new DateTime(2026, 10, 14),
            DueDate = new DateTime(2026, 10, 28),
            CustomerName = "Apex Retailers Pvt Ltd",
            CustomerGstin = "29BBBBB1111B2Z6",
            PlaceOfSupply = "Karnataka (29)",
            IsInterState = false,
            Subtotal = 10000m,
            CgstAmount = 900m,
            SgstAmount = 900m,
            IgstAmount = 0m,
            TotalAmount = 11800m,
            Currency = "INR",
            Notes = "Standard 14 days credit term",
            Items =
            [
                new InvoicePdfLineItemDto
                {
                    LineNumber = 1,
                    Description = "High Performance Server Blade",
                    HsnCode = "8471",
                    Quantity = 2,
                    UnitCode = "PCS",
                    UnitPrice = 5000m,
                    DiscountPercent = 0,
                    TaxPercent = 18,
                    TaxableAmount = 10000m,
                    TaxAmount = 1800m,
                    LineTotal = 11800m
                }
            ]
        };

        // Act
        var pdfBytes = _service.GenerateInvoicePdf(request);

        // Assert
        pdfBytes.Should().NotBeNull();
        pdfBytes.Length.Should().BeGreaterThan(200);

        var pdfString = Encoding.Latin1.GetString(pdfBytes);
        pdfString.Should().StartWith("%PDF-1.4");
        pdfString.Should().EndWith("%%EOF\n");
        pdfString.Should().Contain("TAX INVOICE");
        pdfString.Should().Contain("INV-2026-0001");
        pdfString.Should().Contain("Global Distributors Ltd");
        pdfString.Should().Contain("29AAAAA0000A1Z5");
        pdfString.Should().Contain("11800.00");
    }

    [Fact]
    public void GenerateInvoicePdf_InterStateInvoice_IncludesIgstInSummary()
    {
        // Arrange
        var request = new InvoicePdfRequestDto
        {
            CompanyName = "Apex Supplies",
            CompanyGstin = "29AAAAA0000A1Z5",
            InvoiceNumber = "INV-INTER-99",
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            CustomerName = "Interstate Trading Co",
            CustomerGstin = "27CCCCCC2222C3Z7",
            PlaceOfSupply = "Maharashtra (27)",
            IsInterState = true,
            Subtotal = 20000m,
            CgstAmount = 0m,
            SgstAmount = 0m,
            IgstAmount = 3600m,
            TotalAmount = 23600m,
            Currency = "INR"
        };

        // Act
        var pdfBytes = _service.GenerateInvoicePdf(request);

        // Assert
        var pdfString = Encoding.Latin1.GetString(pdfBytes);
        pdfString.Should().Contain("Integrated Tax (IGST)");
        pdfString.Should().Contain("23600.00");
    }
}
