using System.Text.Json;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Settings;

/// <summary>The value types a setting can have. Money is a whole number of paise.</summary>
public static class AppSettingValueTypes
{
    public const string Boolean = "boolean";
    public const string WholeNumber = "integer";
    public const string Money = "money";
    public const string Text = "text";
}

/// <summary>One setting as the admin page shows it: definition, current value, labels and who changed it last.</summary>
public sealed record AppSettingDto(
    Guid Id,
    string Key,
    string GroupCode,
    string ValueType,
    JsonElement Value,
    JsonElement DefaultValue,
    long? MinValue,
    long? MaxValue,
    int? MaxLength,
    bool IsPublic,
    int SortOrder,
    int Version,
    string LabelEn,
    string LabelHi,
    string? DescriptionEn,
    string? DescriptionHi,
    DateTimeOffset UpdatedAt,
    string? UpdatedByName);

/// <summary>A setting's current value, as cached for reading (value is raw JSON).</summary>
public sealed record AppSettingValue(string Key, string ValueJson, bool IsPublic);

public static class AppSettingErrors
{
    public static readonly Error NotFound = Error.NotFound("settings.not_found", "Setting not found.");

    public static readonly Error InvalidValue =
        Error.Validation("settings.invalid_value", "The value does not match the setting's type or limits.");

    public static readonly Error Changed =
        Error.Conflict("settings.changed", "Someone else changed this setting. Reload and try again.");
}

/// <summary>Data access for app_settings (Dapper in Infrastructure).</summary>
public interface IAppSettingRepository
{
    Task<IReadOnlyList<AppSettingDto>> ListAsync(CancellationToken cancellationToken);

    Task<AppSettingDto?> GetAsync(string key, CancellationToken cancellationToken);

    /// <summary>Sets the value if <paramref name="expectedVersion"/> is still current; false when someone saved first.</summary>
    Task<bool> UpdateValueAsync(Guid id, string valueJson, int expectedVersion, Guid updatedBy, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<AppSettingValue>> GetValuesAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Typed, cached reads of the current settings for use anywhere in the API. Cleared when an admin saves.
/// An unknown key is a programming error and throws.
/// </summary>
public interface IAppSettings
{
    Task<bool> GetBooleanAsync(string key, CancellationToken cancellationToken);

    Task<long> GetInt64Async(string key, CancellationToken cancellationToken);

    Task<string> GetTextAsync(string key, CancellationToken cancellationToken);

    /// <summary>Settings marked public (safe for customers, providers and the mobile app), by key.</summary>
    Task<IReadOnlyDictionary<string, JsonElement>> GetPublicAsync(CancellationToken cancellationToken);

    Task InvalidateAsync(CancellationToken cancellationToken);
}
