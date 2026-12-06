using System.Text.Json;

namespace VishwakarmaKaushal.Application.Settings;

public sealed class AppSettingQueries(IAppSettingRepository repository, IAppSettings settings)
{
    /// <summary>Every setting with its definition and labels (admin page).</summary>
    public Task<IReadOnlyList<AppSettingDto>> ListAsync(CancellationToken ct) => repository.ListAsync(ct);

    /// <summary>Public settings only, from the cache (no sign-in needed).</summary>
    public Task<IReadOnlyDictionary<string, JsonElement>> GetPublicAsync(CancellationToken ct) => settings.GetPublicAsync(ct);
}
