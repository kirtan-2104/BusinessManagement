using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Entities;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Customization.Services;

public interface IDocumentTemplateService
{
    Task<Result<List<DocumentTemplateDto>>> GetTemplatesAsync(string? documentType = null, CancellationToken cancellationToken = default);
    Task<Result<DocumentTemplateDto>> GetDefaultTemplateAsync(string documentType, CancellationToken cancellationToken = default);
    Task<Result<DocumentTemplateDto>> CreateTemplateAsync(CreateDocumentTemplateRequest request, CancellationToken cancellationToken = default);
    Task<Result<DocumentTemplateDto>> UpdateTemplateAsync(Guid id, UpdateDocumentTemplateRequest request, CancellationToken cancellationToken = default);
    Task<Result<bool>> DeleteTemplateAsync(Guid id, CancellationToken cancellationToken = default);
}

public class DocumentTemplateService : IDocumentTemplateService
{
    private readonly CustomizationDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public DocumentTemplateService(CustomizationDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<DocumentTemplateDto>>> GetTemplatesAsync(string? documentType = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.DocumentTemplates.AsQueryable();

        if (!string.IsNullOrWhiteSpace(documentType))
        {
            query = query.Where(t => t.DocumentType == documentType.Trim());
        }

        var list = await query
            .OrderByDescending(t => t.IsDefault)
            .ThenBy(t => t.TemplateName)
            .Select(t => new DocumentTemplateDto(
                t.Id,
                t.DocumentType,
                t.TemplateName,
                t.IsDefault,
                t.HeaderHtmlOrText,
                t.FooterHtmlOrText,
                t.TermsAndConditions,
                t.ShowLogo,
                t.PrimaryColorHex,
                t.FontFamily,
                t.LayoutOptionsJson))
            .ToListAsync(cancellationToken);

        return Result<List<DocumentTemplateDto>>.Success(list);
    }

    public async Task<Result<DocumentTemplateDto>> GetDefaultTemplateAsync(string documentType, CancellationToken cancellationToken = default)
    {
        var normalizedType = documentType.Trim();
        var template = await _dbContext.DocumentTemplates
            .Where(t => t.DocumentType == normalizedType && t.IsDefault)
            .Select(t => new DocumentTemplateDto(
                t.Id,
                t.DocumentType,
                t.TemplateName,
                t.IsDefault,
                t.HeaderHtmlOrText,
                t.FooterHtmlOrText,
                t.TermsAndConditions,
                t.ShowLogo,
                t.PrimaryColorHex,
                t.FontFamily,
                t.LayoutOptionsJson))
            .FirstOrDefaultAsync(cancellationToken);

        if (template == null)
        {
            // Fallback to first available or built-in default
            var fallback = await _dbContext.DocumentTemplates
                .Where(t => t.DocumentType == normalizedType)
                .Select(t => new DocumentTemplateDto(
                    t.Id,
                    t.DocumentType,
                    t.TemplateName,
                    t.IsDefault,
                    t.HeaderHtmlOrText,
                    t.FooterHtmlOrText,
                    t.TermsAndConditions,
                    t.ShowLogo,
                    t.PrimaryColorHex,
                    t.FontFamily,
                    t.LayoutOptionsJson))
                .FirstOrDefaultAsync(cancellationToken);

            if (fallback != null)
                return Result<DocumentTemplateDto>.Success(fallback);

            // Synthesize standard system template
            return Result<DocumentTemplateDto>.Success(new DocumentTemplateDto(
                Guid.Empty,
                normalizedType,
                "Standard Default",
                true,
                null,
                "Thank you for your business!",
                "Standard 30 days payment terms apply.",
                true,
                "#3B82F6",
                "Inter, sans-serif",
                null));
        }

        return Result<DocumentTemplateDto>.Success(template);
    }

    public async Task<Result<DocumentTemplateDto>> CreateTemplateAsync(CreateDocumentTemplateRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var normalizedType = request.DocumentType.Trim();

        // If marked default, unset any existing default for this document type
        if (request.IsDefault)
        {
            var existingDefaults = await _dbContext.DocumentTemplates
                .Where(t => t.DocumentType == normalizedType && t.IsDefault)
                .ToListAsync(cancellationToken);

            foreach (var t in existingDefaults)
            {
                t.SetDefault(false);
            }
        }

        var template = new DocumentTemplate(
            Guid.NewGuid(),
            tenantId,
            normalizedType,
            request.TemplateName,
            request.IsDefault,
            request.HeaderHtmlOrText,
            request.FooterHtmlOrText,
            request.TermsAndConditions,
            request.ShowLogo,
            request.PrimaryColorHex,
            request.FontFamily,
            request.LayoutOptionsJson);

        await _dbContext.DocumentTemplates.AddAsync(template, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new DocumentTemplateDto(
            template.Id,
            template.DocumentType,
            template.TemplateName,
            template.IsDefault,
            template.HeaderHtmlOrText,
            template.FooterHtmlOrText,
            template.TermsAndConditions,
            template.ShowLogo,
            template.PrimaryColorHex,
            template.FontFamily,
            template.LayoutOptionsJson);

        return Result<DocumentTemplateDto>.Success(dto);
    }

    public async Task<Result<DocumentTemplateDto>> UpdateTemplateAsync(Guid id, UpdateDocumentTemplateRequest request, CancellationToken cancellationToken = default)
    {
        var template = await _dbContext.DocumentTemplates.FindAsync(new object[] { id }, cancellationToken);
        if (template == null)
        {
            return Result<DocumentTemplateDto>.Failure(Error.NotFound("DocumentTemplate", id));
        }

        if (request.IsDefault && !template.IsDefault)
        {
            var existingDefaults = await _dbContext.DocumentTemplates
                .Where(t => t.DocumentType == template.DocumentType && t.IsDefault && t.Id != id)
                .ToListAsync(cancellationToken);

            foreach (var t in existingDefaults)
            {
                t.SetDefault(false);
            }
        }

        template.Update(
            request.TemplateName,
            request.IsDefault,
            request.HeaderHtmlOrText,
            request.FooterHtmlOrText,
            request.TermsAndConditions,
            request.ShowLogo,
            request.PrimaryColorHex,
            request.FontFamily,
            request.LayoutOptionsJson);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new DocumentTemplateDto(
            template.Id,
            template.DocumentType,
            template.TemplateName,
            template.IsDefault,
            template.HeaderHtmlOrText,
            template.FooterHtmlOrText,
            template.TermsAndConditions,
            template.ShowLogo,
            template.PrimaryColorHex,
            template.FontFamily,
            template.LayoutOptionsJson);

        return Result<DocumentTemplateDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var template = await _dbContext.DocumentTemplates.FindAsync(new object[] { id }, cancellationToken);
        if (template == null)
        {
            return Result<bool>.Failure(Error.NotFound("DocumentTemplate", id));
        }

        _dbContext.DocumentTemplates.Remove(template);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
