using Microsoft.Extensions.Caching.Hybrid;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;

namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>
/// Caches each user's status, security stamp, roles and permissions for one minute, so authenticated requests
/// rarely hit the database. Cleared immediately when roles or the security stamp change.
/// </summary>
public sealed class UserAccessCache(HybridCache cache, IUserRepository users) : IUserAccessCache
{
    private static readonly HybridCacheEntryOptions EntryOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(1),
        LocalCacheExpiration = TimeSpan.FromMinutes(1),
    };

    public async Task<UserAccess?> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            Key(userId),
            (users, userId),
            static async (state, ct) => await state.users.GetAccessAsync(state.userId, ct).ConfigureAwait(false),
            EntryOptions,
            cancellationToken: cancellationToken).ConfigureAwait(false);

    public async Task InvalidateAsync(Guid userId, CancellationToken cancellationToken) =>
        await cache.RemoveAsync(Key(userId), cancellationToken).ConfigureAwait(false);

    private static string Key(Guid userId) => $"user-access:{userId:N}";
}
