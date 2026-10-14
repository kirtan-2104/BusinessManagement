using BusinessManagement.Platform.Customization.Enums;

namespace BusinessManagement.Platform.Customization.DTOs;

public record CustomFieldDefinitionDto(
    Guid Id,
    string EntityType,
    string FieldName,
    string Label,
    CustomFieldType FieldType,
    bool IsRequired,
    string? DefaultValue,
    string? OptionsJson,
    int SortOrder,
    bool IsActive);

public record CreateCustomFieldRequest(
    string EntityType,
    string FieldName,
    string Label,
    CustomFieldType FieldType,
    bool IsRequired = false,
    string? DefaultValue = null,
    string? OptionsJson = null,
    int SortOrder = 0);

public record UpdateCustomFieldRequest(
    string Label,
    bool IsRequired,
    string? DefaultValue,
    string? OptionsJson,
    int SortOrder,
    bool IsActive);

public record CustomFieldValueDto(
    Guid Id,
    Guid EntityId,
    Guid CustomFieldDefinitionId,
    string FieldName,
    string Label,
    CustomFieldType FieldType,
    string? ValueString,
    decimal? ValueNumber,
    DateTime? ValueDate,
    bool? ValueBoolean);

public record SetCustomFieldValueRequest(
    Guid CustomFieldDefinitionId,
    string? ValueString = null,
    decimal? ValueNumber = null,
    DateTime? ValueDate = null,
    bool? ValueBoolean = null);
