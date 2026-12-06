using System.Text.Json;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Settings;

/// <summary>Admin changes to setting values. Checked against the setting's type and limits; every change is audited.</summary>
public sealed class AppSettingCommands(
    IAppSettingRepository repository,
    IAppSettings settings,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result> UpdateAsync(string key, JsonElement value, int version, CancellationToken ct)
    {
        var setting = await repository.GetAsync(key, ct).ConfigureAwait(false);
        if (setting is null)
        {
            return AppSettingErrors.NotFound;
        }

        var normalized = Normalize(setting, value);
        return normalized is null
            ? AppSettingErrors.InvalidValue
            : await SaveAsync(setting, normalized, version, "setting.updated", ct).ConfigureAwait(false);
    }

    public async Task<Result> ResetAsync(string key, int version, CancellationToken ct)
    {
        var setting = await repository.GetAsync(key, ct).ConfigureAwait(false);
        return setting is null
            ? AppSettingErrors.NotFound
            : await SaveAsync(setting, setting.DefaultValue.GetRawText(), version, "setting.reset", ct).ConfigureAwait(false);
    }

    private async Task<Result> SaveAsync(AppSettingDto setting, string valueJson, int version, string action, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            if (!await repository.UpdateValueAsync(setting.Id, valueJson, version, adminId, clock.UtcNow, ct).ConfigureAwait(false))
            {
                return AppSettingErrors.Changed;
            }

            await audit.WriteAsync(new AuditEntry(adminId, "admin", action, "app_setting", setting.Id, new
            {
                setting.Key,
                Old = setting.Value,
                New = JsonSerializer.Deserialize<JsonElement>(valueJson),
            }), ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        await settings.InvalidateAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>The value as JSON to store, or null when it does not fit the setting's type and limits.</summary>
    private static string? Normalize(AppSettingDto setting, JsonElement value)
    {
        switch (setting.ValueType)
        {
            case AppSettingValueTypes.Boolean:
                return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetRawText() : null;

            case AppSettingValueTypes.WholeNumber:
            case AppSettingValueTypes.Money:
                if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var number)
                    || number < (setting.MinValue ?? long.MinValue) || number > (setting.MaxValue ?? long.MaxValue))
                {
                    return null;
                }

                return JsonSerializer.Serialize(number);

            case AppSettingValueTypes.Text:
                if (value.ValueKind != JsonValueKind.String)
                {
                    return null;
                }

                var text = value.GetString()!.Trim();
                return text.Length > (setting.MaxLength ?? 2000) ? null : JsonSerializer.Serialize(text);

            default:
                return null;
        }
    }
}
