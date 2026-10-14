namespace BusinessManagement.Platform.Customization.DTOs;

public record LabelOverrideDto(
    Guid Id,
    string Category,
    string Key,
    string DefaultValue,
    string CustomValue);

public record SetLabelOverrideRequest(
    string Category,
    string Key,
    string DefaultValue,
    string CustomValue);

public record LabelDictionaryDto(
    Dictionary<string, string> Labels);
