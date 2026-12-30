using System.Text.Json;
using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Settings;

/// <summary>
/// Admin changes to setting values. Checked against the setting's type and limits, and against the setting it belongs
/// with (minimum and maximum commission, reminder and due days); every change is audited.
/// </summary>
public sealed partial class AppSettingCommands(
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
        if (await FindProblemAsync(setting.Key, valueJson, ct).ConfigureAwait(false) is { } problem) return problem;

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

    /// <summary>Contact details must be usable, and paired settings must not contradict each other.</summary>
    private async Task<Error?> FindProblemAsync(string key, string valueJson, CancellationToken ct)
    {
        var value = JsonSerializer.Deserialize<JsonElement>(valueJson);
        switch (key)
        {
            case AppSettingKeys.SupportPhone:
                var phone = value.GetString()!;
                return phone.Length == 0 || (Phone().IsMatch(phone) && phone.Count(char.IsAsciiDigit) is >= 7 and <= 15)
                    ? null
                    : AppSettingErrors.InvalidPhone;

            case AppSettingKeys.SupportEmail:
                var email = value.GetString()!;
                return email.Length == 0 || Email().IsMatch(email) ? null : AppSettingErrors.InvalidEmail;

            case AppSettingKeys.CommissionMinPaise:
                return Contradicts(value.GetInt64(), await StoredAsync(AppSettingKeys.CommissionMaxPaise, ct).ConfigureAwait(false));

            case AppSettingKeys.CommissionMaxPaise:
                return Contradicts(await StoredAsync(AppSettingKeys.CommissionMinPaise, ct).ConfigureAwait(false), value.GetInt64());

            case AppSettingKeys.CommissionWarningDays:
                return value.GetInt64() > await StoredAsync(AppSettingKeys.CommissionDueDays, ct).ConfigureAwait(false)
                    ? AppSettingErrors.ReminderAfterDue
                    : null;

            case AppSettingKeys.CommissionDueDays:
                return value.GetInt64() < await StoredAsync(AppSettingKeys.CommissionWarningDays, ct).ConfigureAwait(false)
                    ? AppSettingErrors.ReminderAfterDue
                    : null;

            default:
                return null;
        }

        // A maximum of 0 means no maximum (CommissionRules.Calculate).
        static Error? Contradicts(long min, long max) => max > 0 && min > max ? AppSettingErrors.CommissionMinAboveMax : null;
    }

    /// <summary>The value in the database, not the cached one.</summary>
    private async Task<long> StoredAsync(string key, CancellationToken ct) =>
        (await repository.GetAsync(key, ct).ConfigureAwait(false) ?? throw new InvalidOperationException($"Setting {key} is missing."))
        .Value.GetInt64();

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

    [GeneratedRegex(@"^\+?[0-9(][0-9 ()-]*$")]
    private static partial Regex Phone();

    [GeneratedRegex(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}$")]
    private static partial Regex Email();
}
