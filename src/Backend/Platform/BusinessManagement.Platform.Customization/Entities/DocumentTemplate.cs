using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Customization.Entities;

public class DocumentTemplate : Entity<Guid>, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public string DocumentType { get; private set; } = string.Empty; // "TaxInvoice", "SalesOrder", "PurchaseOrder", "DeliveryNote", "Receipt"
    public string TemplateName { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public string? HeaderHtmlOrText { get; private set; }
    public string? FooterHtmlOrText { get; private set; }
    public string? TermsAndConditions { get; private set; }
    public bool ShowLogo { get; private set; } = true;
    public string PrimaryColorHex { get; private set; } = "#3B82F6";
    public string FontFamily { get; private set; } = "Inter, sans-serif";
    public string? LayoutOptionsJson { get; private set; }

    protected DocumentTemplate() { }

    public DocumentTemplate(
        Guid id,
        Guid tenantId,
        string documentType,
        string templateName,
        bool isDefault = false,
        string? headerHtmlOrText = null,
        string? footerHtmlOrText = null,
        string? termsAndConditions = null,
        bool showLogo = true,
        string primaryColorHex = "#3B82F6",
        string fontFamily = "Inter, sans-serif",
        string? layoutOptionsJson = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(documentType))
            throw new ArgumentException("Document type is required.", nameof(documentType));
        if (string.IsNullOrWhiteSpace(templateName))
            throw new ArgumentException("Template name is required.", nameof(templateName));

        TenantId = tenantId;
        DocumentType = documentType.Trim();
        TemplateName = templateName.Trim();
        IsDefault = isDefault;
        HeaderHtmlOrText = headerHtmlOrText;
        FooterHtmlOrText = footerHtmlOrText;
        TermsAndConditions = termsAndConditions;
        ShowLogo = showLogo;
        PrimaryColorHex = string.IsNullOrWhiteSpace(primaryColorHex) ? "#3B82F6" : primaryColorHex.Trim();
        FontFamily = string.IsNullOrWhiteSpace(fontFamily) ? "Inter, sans-serif" : fontFamily.Trim();
        LayoutOptionsJson = layoutOptionsJson;
    }

    public void Update(
        string templateName,
        bool isDefault,
        string? headerHtmlOrText,
        string? footerHtmlOrText,
        string? termsAndConditions,
        bool showLogo,
        string primaryColorHex,
        string fontFamily,
        string? layoutOptionsJson)
    {
        if (string.IsNullOrWhiteSpace(templateName))
            throw new ArgumentException("Template name is required.", nameof(templateName));

        TemplateName = templateName.Trim();
        IsDefault = isDefault;
        HeaderHtmlOrText = headerHtmlOrText;
        FooterHtmlOrText = footerHtmlOrText;
        TermsAndConditions = termsAndConditions;
        ShowLogo = showLogo;
        PrimaryColorHex = string.IsNullOrWhiteSpace(primaryColorHex) ? "#3B82F6" : primaryColorHex.Trim();
        FontFamily = string.IsNullOrWhiteSpace(fontFamily) ? "Inter, sans-serif" : fontFamily.Trim();
        LayoutOptionsJson = layoutOptionsJson;
    }

    public void SetDefault(bool isDefault) => IsDefault = isDefault;
}
