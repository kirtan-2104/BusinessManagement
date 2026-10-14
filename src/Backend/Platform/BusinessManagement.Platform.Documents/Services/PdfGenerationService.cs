using System.Globalization;
using System.Text;
using BusinessManagement.Platform.Documents.DTOs;

namespace BusinessManagement.Platform.Documents.Services;

public class PdfGenerationService : IPdfGenerationService
{
    public byte[] GenerateInvoicePdf(InvoicePdfRequestDto invoice)
    {
        var content = new StringBuilder();

        // Colors
        const string primaryBlue = "0.08 0.22 0.44"; // #143870
        const string textDark = "0.12 0.14 0.18";    // #1F242E
        const string textMuted = "0.42 0.45 0.50";   // #6B7280
        const string borderLine = "0.85 0.88 0.92";  // #D9E0EB
        const string bgLight = "0.96 0.97 0.99";     // #F5F7FB

        // Page Background / Header Banner
        // Draw top accent strip
        content.AppendLine($"{primaryBlue} rg");
        content.AppendLine("30 806 535 6 re f");

        // Header Title
        DrawText(content, 35, 782, "/F2", 18, primaryBlue, EscapePdf(invoice.CompanyName.ToUpperInvariant()));
        DrawText(content, 430, 782, "/F2", 18, primaryBlue, "TAX INVOICE");

        // Subheader Details (Company info left, Invoice info right)
        DrawText(content, 35, 765, "/F1", 9, textDark, $"GSTIN: {EscapePdf(invoice.CompanyGstin)}");
        if (!string.IsNullOrWhiteSpace(invoice.CompanyAddress))
        {
            DrawText(content, 35, 752, "/F1", 9, textMuted, EscapePdf(invoice.CompanyAddress));
        }
        DrawText(content, 35, 739, "/F1", 9, textMuted, $"State: {EscapePdf(invoice.CompanyState)}");

        // Invoice Meta Box
        DrawText(content, 410, 765, "/F2", 9, textDark, "Invoice No:");
        DrawText(content, 480, 765, "/F1", 9, textDark, EscapePdf(invoice.InvoiceNumber));

        DrawText(content, 410, 752, "/F2", 9, textDark, "Invoice Date:");
        DrawText(content, 480, 752, "/F1", 9, textDark, invoice.InvoiceDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture));

        DrawText(content, 410, 739, "/F2", 9, textDark, "Due Date:");
        DrawText(content, 480, 739, "/F1", 9, textDark, invoice.DueDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture));

        // Horizontal Separator
        content.AppendLine($"{borderLine} RG");
        content.AppendLine("1 w");
        content.AppendLine("30 725 m 565 725 l S");

        // Bill To Box (x=30, y=660, w=260, h=55)
        content.AppendLine($"{bgLight} rg");
        content.AppendLine("30 660 260 55 re f");
        content.AppendLine($"{borderLine} RG");
        content.AppendLine("30 660 260 55 re S");

        DrawText(content, 38, 700, "/F2", 9, primaryBlue, "BILL TO (CUSTOMER)");
        DrawText(content, 38, 686, "/F2", 10, textDark, Truncate(invoice.CustomerName, 32));
        DrawText(content, 38, 674, "/F1", 8.5f, textDark, $"GSTIN: {EscapePdf(invoice.CustomerGstin)}");
        DrawText(content, 38, 663, "/F1", 8.5f, textMuted, $"Place of Supply: {EscapePdf(invoice.PlaceOfSupply)}");

        // Shipping / Place of Supply Box (x=305, y=660, w=260, h=55)
        content.AppendLine($"{bgLight} rg");
        content.AppendLine("305 660 260 55 re f");
        content.AppendLine($"{borderLine} RG");
        content.AppendLine("305 660 260 55 re S");

        DrawText(content, 313, 700, "/F2", 9, primaryBlue, "TAX & TRANSACTION DETAILS");
        DrawText(content, 313, 686, "/F1", 8.5f, textDark, $"Supply Type: {(invoice.IsInterState ? "Inter-State (IGST)" : "Intra-State (CGST + SGST)")}");
        DrawText(content, 313, 674, "/F1", 8.5f, textDark, $"Currency: {invoice.Currency} | Reverse Charge: No");
        DrawText(content, 313, 663, "/F1", 8.5f, textMuted, $"Generated At: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");

        // Table Header (y=625, h=22)
        var tableTop = 625f;
        content.AppendLine($"{primaryBlue} rg");
        content.AppendLine($"30 {tableTop} 535 20 re f");

        DrawText(content, 35, tableTop + 6, "/F2", 8.5f, "1 1 1", "#");
        DrawText(content, 55, tableTop + 6, "/F2", 8.5f, "1 1 1", "Item Description");
        DrawText(content, 235, tableTop + 6, "/F2", 8.5f, "1 1 1", "HSN/SAC");
        DrawText(content, 290, tableTop + 6, "/F2", 8.5f, "1 1 1", "Qty");
        DrawText(content, 335, tableTop + 6, "/F2", 8.5f, "1 1 1", "Unit Price");
        DrawText(content, 395, tableTop + 6, "/F2", 8.5f, "1 1 1", "Taxable");
        DrawText(content, 455, tableTop + 6, "/F2", 8.5f, "1 1 1", "Tax");
        DrawText(content, 510, tableTop + 6, "/F2", 8.5f, "1 1 1", "Total");

        // Table Rows
        var currentY = tableTop - 20;
        var rowHeight = 18f;
        var isOdd = false;

        foreach (var item in invoice.Items)
        {
            if (isOdd)
            {
                content.AppendLine($"{bgLight} rg");
                content.AppendLine($"30 {currentY} 535 {rowHeight} re f");
            }

            content.AppendLine($"{borderLine} RG");
            content.AppendLine($"30 {currentY} m 565 {currentY} l S");

            DrawText(content, 35, currentY + 5, "/F1", 8, textDark, item.LineNumber.ToString(CultureInfo.InvariantCulture));
            DrawText(content, 55, currentY + 5, "/F1", 8, textDark, Truncate(item.Description, 28));
            DrawText(content, 235, currentY + 5, "/F1", 8, textMuted, item.HsnCode ?? "-");
            DrawText(content, 290, currentY + 5, "/F1", 8, textDark, $"{item.Quantity:0.##} {item.UnitCode}");
            DrawText(content, 335, currentY + 5, "/F1", 8, textDark, item.UnitPrice.ToString("F2", CultureInfo.InvariantCulture));
            DrawText(content, 395, currentY + 5, "/F1", 8, textDark, item.TaxableAmount.ToString("F2", CultureInfo.InvariantCulture));
            DrawText(content, 455, currentY + 5, "/F1", 8, textDark, $"{item.TaxAmount:F2} ({item.TaxPercent:0.#}%)");
            DrawText(content, 510, currentY + 5, "/F2", 8, textDark, item.LineTotal.ToString("F2", CultureInfo.InvariantCulture));

            currentY -= rowHeight;
            isOdd = !isOdd;
            if (currentY < 180) break; // page limit for 1-page standard invoice
        }

        // Bottom border of table
        content.AppendLine($"{borderLine} RG");
        content.AppendLine($"30 {currentY} m 565 {currentY} l S");

        // Summary Section (right-aligned card)
        var summaryY = currentY - 10;
        var summaryBoxHeight = 85f;
        var summaryBoxTop = summaryY - summaryBoxHeight;

        // Notes Box on left
        if (!string.IsNullOrWhiteSpace(invoice.Notes))
        {
            content.AppendLine($"{bgLight} rg");
            content.AppendLine($"30 {summaryBoxTop} 270 {summaryBoxHeight} re f");
            content.AppendLine($"{borderLine} RG");
            content.AppendLine($"30 {summaryBoxTop} 270 {summaryBoxHeight} re S");

            DrawText(content, 38, summaryBoxTop + summaryBoxHeight - 14, "/F2", 8.5f, primaryBlue, "NOTES / TERMS");
            DrawText(content, 38, summaryBoxTop + summaryBoxHeight - 28, "/F1", 8, textDark, Truncate(invoice.Notes, 45));
            DrawText(content, 38, summaryBoxTop + summaryBoxHeight - 40, "/F1", 7.5f, textMuted, "Thank you for your business. Payment is due as per agreed terms.");
        }

        // Totals Card on right
        content.AppendLine($"{bgLight} rg");
        content.AppendLine($"320 {summaryBoxTop} 245 {summaryBoxHeight} re f");
        content.AppendLine($"{borderLine} RG");
        content.AppendLine($"320 {summaryBoxTop} 245 {summaryBoxHeight} re S");

        var curTotY = summaryBoxTop + summaryBoxHeight - 14;
        DrawText(content, 330, curTotY, "/F1", 8.5f, textMuted, "Subtotal:");
        DrawText(content, 490, curTotY, "/F1", 8.5f, textDark, $"{invoice.Currency} {invoice.Subtotal:F2}");

        if (invoice.IsInterState)
        {
            curTotY -= 14;
            DrawText(content, 330, curTotY, "/F1", 8.5f, textMuted, "Integrated Tax (IGST):");
            DrawText(content, 490, curTotY, "/F1", 8.5f, textDark, $"{invoice.Currency} {invoice.IgstAmount:F2}");
        }
        else
        {
            curTotY -= 13;
            DrawText(content, 330, curTotY, "/F1", 8.5f, textMuted, "Central Tax (CGST):");
            DrawText(content, 490, curTotY, "/F1", 8.5f, textDark, $"{invoice.Currency} {invoice.CgstAmount:F2}");

            curTotY -= 13;
            DrawText(content, 330, curTotY, "/F1", 8.5f, textMuted, "State Tax (SGST):");
            DrawText(content, 490, curTotY, "/F1", 8.5f, textDark, $"{invoice.Currency} {invoice.SgstAmount:F2}");
        }

        // Highlight Grand Total Bar
        content.AppendLine($"{primaryBlue} rg");
        content.AppendLine($"320 {summaryBoxTop} 245 22 re f");
        DrawText(content, 330, summaryBoxTop + 7, "/F2", 9.5f, "1 1 1", "TOTAL AMOUNT DUE:");
        DrawText(content, 470, summaryBoxTop + 7, "/F2", 10f, "1 1 1", $"{invoice.Currency} {invoice.TotalAmount:F2}");

        // Footer & Signature Area
        var footerY = 50f;
        content.AppendLine($"{borderLine} RG");
        content.AppendLine($"30 {footerY + 35} m 565 {footerY + 35} l S");

        DrawText(content, 35, footerY + 22, "/F1", 7.5f, textMuted, "This is a computer-generated tax invoice and requires no physical stamp.");
        DrawText(content, 35, footerY + 10, "/F1", 7.5f, textMuted, "Subject to local jurisdiction. Goods once sold will not be taken back.");

        DrawText(content, 420, footerY + 22, "/F2", 8f, textDark, $"For {Truncate(invoice.CompanyName, 24)}");
        DrawText(content, 420, footerY + 5, "/F1", 7.5f, textMuted, "Authorized Signatory");

        return BuildPdfDocument(content.ToString());
    }

    private static void DrawText(
        StringBuilder sb,
        float x,
        float y,
        string fontResource,
        float fontSize,
        string rgbColor,
        string text)
    {
        sb.AppendLine("BT");
        sb.AppendLine($"{rgbColor} rg");
        sb.AppendLine($"{fontResource} {fontSize.ToString(CultureInfo.InvariantCulture)} Tf");
        sb.AppendLine($"{x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)} Td");
        sb.AppendLine($"({text}) Tj");
        sb.AppendLine("ET");
    }

    private static string EscapePdf(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        return input
            .Replace("\\", "\\\\")
            .Replace("(", "\\(")
            .Replace(")", "\\)")
            .Replace("\r", " ")
            .Replace("\n", " ");
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var clean = EscapePdf(value);
        return clean.Length <= maxLength ? clean : clean[..maxLength] + "...";
    }

    private static byte[] BuildPdfDocument(string streamContent)
    {
        var streamBytes = Encoding.Latin1.GetBytes(streamContent);
        using var ms = new MemoryStream();
        using var writer = new StreamWriter(ms, Encoding.Latin1, 1024, leaveOpen: true);

        // Header
        writer.Write("%PDF-1.4\n");
        writer.Flush();

        var offsets = new List<long>();

        // 1 0 obj: Catalog
        offsets.Add(ms.Position);
        writer.Write("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        writer.Flush();

        // 2 0 obj: Pages
        offsets.Add(ms.Position);
        writer.Write("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        writer.Flush();

        // 3 0 obj: Page
        offsets.Add(ms.Position);
        writer.Write("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595.28 841.89] /Contents 4 0 R /Resources << /Font << /F1 5 0 R /F2 6 0 R >> >> >>\nendobj\n");
        writer.Flush();

        // 4 0 obj: Stream content
        offsets.Add(ms.Position);
        writer.Write($"4 0 obj\n<< /Length {streamBytes.Length} >>\nstream\n");
        writer.Flush();
        ms.Write(streamBytes, 0, streamBytes.Length);
        writer.Write("\nendstream\nendobj\n");
        writer.Flush();

        // 5 0 obj: Font Helvetica (F1)
        offsets.Add(ms.Position);
        writer.Write("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");
        writer.Flush();

        // 6 0 obj: Font Helvetica-Bold (F2)
        offsets.Add(ms.Position);
        writer.Write("6 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");
        writer.Flush();

        // XRef Table
        var startXref = ms.Position;
        writer.Write("xref\n");
        writer.Write($"0 {offsets.Count + 1}\n");
        writer.Write("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            writer.Write($"{offset:D10} 00000 n \n");
        }

        // Trailer
        writer.Write("trailer\n");
        writer.Write($"<< /Size {offsets.Count + 1} /Root 1 0 R >>\n");
        writer.Write("startxref\n");
        writer.Write($"{startXref}\n");
        writer.Write("%%EOF\n");
        writer.Flush();

        return ms.ToArray();
    }
}
