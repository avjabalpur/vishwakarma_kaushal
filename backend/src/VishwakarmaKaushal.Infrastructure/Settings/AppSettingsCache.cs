using System.Text.Json;
using Microsoft.Extensions.Caching.Hybrid;
using VishwakarmaKaushal.Application.Settings;

namespace VishwakarmaKaushal.Infrastructure.Settings;

/// <summary>
/// All setting values in one cache entry (a handful of rows). Cleared on this instance the moment an admin saves;
/// other API instances pick up the change within <see cref="Lifetime"/> (there is no shared cache yet).
/// </summary>
public sealed class AppSettingsCache(HybridCache cache, IAppSettingRepository repository) : IAppSettings
{
    private const string CacheKey = "app-settings";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    private static readonly HybridCacheEntryOptions EntryOptions = new()
    {
        Expiration = Lifetime,
        LocalCacheExpiration = Lifetime,
    };

    public async Task<bool> GetBooleanAsync(string key, CancellationToken cancellationToken) =>
        (await GetAsync(key, cancellationToken).ConfigureAwait(false)).GetBoolean();

    public async Task<long> GetInt64Async(string key, CancellationToken cancellationToken) =>
        (await GetAsync(key, cancellationToken).ConfigureAwait(false)).GetInt64();

    public async Task<string> GetTextAsync(string key, CancellationToken cancellationToken) =>
        (await GetAsync(key, cancellationToken).ConfigureAwait(false)).GetString() ?? string.Empty;

    public async Task<IReadOnlyDictionary<string, JsonElement>> GetPublicAsync(CancellationToken cancellationToken) =>
        (await LoadAsync(cancellationToken).ConfigureAwait(false))
        .Where(v => v.IsPublic)
        .ToDictionary(v => v.Key, v => JsonSerializer.Deserialize<JsonElement>(v.ValueJson), StringComparer.Ordinal);

    public async Task InvalidateAsync(CancellationToken cancellationToken) =>
        await cache.RemoveAsync(CacheKey, cancellationToken).ConfigureAwait(false);

    private async Task<JsonElement> GetAsync(string key, CancellationToken cancellationToken)
    {
        var values = await LoadAsync(cancellationToken).ConfigureAwait(false);
        var value = values.FirstOrDefault(v => v.Key == key)
            ?? throw new InvalidOperationException($"Unknown app setting '{key}'. Add it with a migration first.");
        return JsonSerializer.Deserialize<JsonElement>(value.ValueJson);
    }

    private async Task<List<AppSettingValue>> LoadAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            CacheKey,
            repository,
            static async (repo, ct) => (await repo.GetValuesAsync(ct).ConfigureAwait(false)).ToList(),
            EntryOptions,
            cancellationToken: cancellationToken).ConfigureAwait(false);
}
