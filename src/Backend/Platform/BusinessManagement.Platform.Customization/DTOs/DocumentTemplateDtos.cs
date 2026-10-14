namespace BusinessManagement.Platform.Customization.DTOs;

public record DocumentTemplateDto(
    Guid Id,
    string DocumentType,
    string TemplateName,
    bool IsDefault,
    string? HeaderHtmlOrText,
    string? FooterHtmlOrText,
    string? TermsAndConditions,
    bool ShowLogo,
    string PrimaryColorHex,
    string FontFamily,
    string? LayoutOptionsJson);

public record CreateDocumentTemplateRequest(
    string DocumentType,
    string TemplateName,
    bool IsDefault = false,
    string? HeaderHtmlOrText = null,
    string? FooterHtmlOrText = null,
    string? TermsAndConditions = null,
    bool ShowLogo = true,
    string PrimaryColorHex = "#3B82F6",
    string FontFamily = "Inter, sans-serif",
    string? LayoutOptionsJson = null);

public record UpdateDocumentTemplateRequest(
    string TemplateName,
    bool IsDefault,
    string? HeaderHtmlOrText,
    string? FooterHtmlOrText,
    string? TermsAndConditions,
    bool ShowLogo,
    string PrimaryColorHex,
    string FontFamily,
    string? LayoutOptionsJson);
