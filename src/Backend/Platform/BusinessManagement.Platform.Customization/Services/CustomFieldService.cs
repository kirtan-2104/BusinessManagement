using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Entities;
using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Customization.Services;

public interface ICustomFieldService
{
    Task<Result<List<CustomFieldDefinitionDto>>> GetDefinitionsAsync(string? entityType = null, CancellationToken cancellationToken = default);
    Task<Result<CustomFieldDefinitionDto>> CreateDefinitionAsync(CreateCustomFieldRequest request, CancellationToken cancellationToken = default);
    Task<Result<CustomFieldDefinitionDto>> UpdateDefinitionAsync(Guid id, UpdateCustomFieldRequest request, CancellationToken cancellationToken = default);
    Task<Result<bool>> DeleteDefinitionAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<List<CustomFieldValueDto>>> GetEntityValuesAsync(Guid entityId, CancellationToken cancellationToken = default);
    Task<Result<bool>> SetEntityValuesAsync(Guid entityId, string entityType, List<SetCustomFieldValueRequest> values, CancellationToken cancellationToken = default);
}

public class CustomFieldService : ICustomFieldService
{
    private const int MaxFieldsPerEntityType = 20;
    private readonly CustomizationDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public CustomFieldService(CustomizationDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<CustomFieldDefinitionDto>>> GetDefinitionsAsync(string? entityType = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CustomFieldDefinitions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(d => d.EntityType == entityType.Trim());
        }

        var list = await query
            .OrderBy(d => d.SortOrder)
            .ThenBy(d => d.Label)
            .Select(d => new CustomFieldDefinitionDto(
                d.Id,
                d.EntityType,
                d.FieldName,
                d.Label,
                d.FieldType,
                d.IsRequired,
                d.DefaultValue,
                d.OptionsJson,
                d.SortOrder,
                d.IsActive))
            .ToListAsync(cancellationToken);

        return Result<List<CustomFieldDefinitionDto>>.Success(list);
    }

    public async Task<Result<CustomFieldDefinitionDto>> CreateDefinitionAsync(CreateCustomFieldRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var normalizedEntityType = request.EntityType.Trim();
        var normalizedFieldName = request.FieldName.Trim().ToLowerInvariant();

        // Enforce safety limit: Maximum 20 custom fields per entity type per tenant
        var existingCount = await _dbContext.CustomFieldDefinitions
            .CountAsync(d => d.EntityType == normalizedEntityType, cancellationToken);

        if (existingCount >= MaxFieldsPerEntityType)
        {
            return Result<CustomFieldDefinitionDto>.Failure(
                Error.BusinessRule("MAX_FIELDS_EXCEEDED", $"Maximum limit of {MaxFieldsPerEntityType} custom fields reached for entity '{normalizedEntityType}'."));
        }

        // Check uniqueness of field name for this entity type
        var exists = await _dbContext.CustomFieldDefinitions
            .AnyAsync(d => d.EntityType == normalizedEntityType && d.FieldName == normalizedFieldName, cancellationToken);

        if (exists)
        {
            return Result<CustomFieldDefinitionDto>.Failure(
                Error.BusinessRule("DUPLICATE_FIELD_NAME", $"Field '{normalizedFieldName}' already exists for entity '{normalizedEntityType}'."));
        }

        var definition = new CustomFieldDefinition(
            Guid.NewGuid(),
            tenantId,
            normalizedEntityType,
            normalizedFieldName,
            request.Label,
            request.FieldType,
            request.IsRequired,
            request.DefaultValue,
            request.OptionsJson,
            request.SortOrder);

        await _dbContext.CustomFieldDefinitions.AddAsync(definition, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new CustomFieldDefinitionDto(
            definition.Id,
            definition.EntityType,
            definition.FieldName,
            definition.Label,
            definition.FieldType,
            definition.IsRequired,
            definition.DefaultValue,
            definition.OptionsJson,
            definition.SortOrder,
            definition.IsActive);

        return Result<CustomFieldDefinitionDto>.Success(dto);
    }

    public async Task<Result<CustomFieldDefinitionDto>> UpdateDefinitionAsync(Guid id, UpdateCustomFieldRequest request, CancellationToken cancellationToken = default)
    {
        var definition = await _dbContext.CustomFieldDefinitions.FindAsync(new object[] { id }, cancellationToken);
        if (definition == null)
        {
            return Result<CustomFieldDefinitionDto>.Failure(Error.NotFound("CustomFieldDefinition", id));
        }

        definition.Update(
            request.Label,
            request.IsRequired,
            request.DefaultValue,
            request.OptionsJson,
            request.SortOrder,
            request.IsActive);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new CustomFieldDefinitionDto(
            definition.Id,
            definition.EntityType,
            definition.FieldName,
            definition.Label,
            definition.FieldType,
            definition.IsRequired,
            definition.DefaultValue,
            definition.OptionsJson,
            definition.SortOrder,
            definition.IsActive);

        return Result<CustomFieldDefinitionDto>.Success(dto);
    }

    public async Task<Result<bool>> DeleteDefinitionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var definition = await _dbContext.CustomFieldDefinitions.FindAsync(new object[] { id }, cancellationToken);
        if (definition == null)
        {
            return Result<bool>.Failure(Error.NotFound("CustomFieldDefinition", id));
        }

        _dbContext.CustomFieldDefinitions.Remove(definition);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }

    public async Task<Result<List<CustomFieldValueDto>>> GetEntityValuesAsync(Guid entityId, CancellationToken cancellationToken = default)
    {
        var values = await _dbContext.CustomFieldValues
            .Include(v => v.Definition)
            .Where(v => v.EntityId == entityId)
            .Select(v => new CustomFieldValueDto(
                v.Id,
                v.EntityId,
                v.CustomFieldDefinitionId,
                v.Definition != null ? v.Definition.FieldName : string.Empty,
                v.Definition != null ? v.Definition.Label : string.Empty,
                v.Definition != null ? v.Definition.FieldType : CustomFieldType.Text,
                v.ValueString,
                v.ValueNumber,
                v.ValueDate,
                v.ValueBoolean))
            .ToListAsync(cancellationToken);

        return Result<List<CustomFieldValueDto>>.Success(values);
    }

    public async Task<Result<bool>> SetEntityValuesAsync(Guid entityId, string entityType, List<SetCustomFieldValueRequest> values, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var normalizedEntityType = entityType.Trim();

        var definitions = await _dbContext.CustomFieldDefinitions
            .Where(d => d.EntityType == normalizedEntityType && d.IsActive)
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        var existingValues = await _dbContext.CustomFieldValues
            .Where(v => v.EntityId == entityId)
            .ToDictionaryAsync(v => v.CustomFieldDefinitionId, cancellationToken);

        foreach (var val in values)
        {
            if (!definitions.TryGetValue(val.CustomFieldDefinitionId, out var def))
            {
                continue; // Skip unrecognized definitions
            }

            if (existingValues.TryGetValue(val.CustomFieldDefinitionId, out var existing))
            {
                existing.SetValue(val.ValueString, val.ValueNumber, val.ValueDate, val.ValueBoolean);
            }
            else
            {
                var newRecord = new CustomFieldValue(
                    Guid.NewGuid(),
                    tenantId,
                    entityId,
                    val.CustomFieldDefinitionId,
                    val.ValueString,
                    val.ValueNumber,
                    val.ValueDate,
                    val.ValueBoolean);

                await _dbContext.CustomFieldValues.AddAsync(newRecord, cancellationToken);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
