using System.Security.Cryptography;
using System.Text;
using Dapper;
using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>
/// Random refresh tokens, stored only as SHA-256 hashes and rotated on every use.
/// Presenting an already-rotated token (after a short grace period) revokes the whole login: theft detection.
/// </summary>
public sealed class RefreshTokenStore(DbSession session, IOptions<JwtSettings> options) : IRefreshTokenStore
{
    public async Task<IssuedToken> IssueAsync(Guid userId, Guid sessionFamilyId, ClientType client, string? userAgent,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var (token, _) = await InsertAsync(userId, sessionFamilyId, client, userAgent, now, cancellationToken).ConfigureAwait(false);
        return token;
    }

    public async Task<RefreshRotation> RotateAsync(string refreshToken, string? userAgent, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        var ownTransaction = session.Transaction is null
            ? await session.BeginAsync(cancellationToken).ConfigureAwait(false)
            : null;

        try
        {
            var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

            // Atomic: only one request can rotate a given token.
            var current = await connection.QuerySingleOrDefaultAsync<TokenRow>(new CommandDefinition("""
                UPDATE refresh_tokens SET rotated_at = @Now
                WHERE token_hash = @Hash AND rotated_at IS NULL AND revoked_at IS NULL AND expires_at > @Now
                RETURNING id AS Id, user_id AS UserId, family_id AS FamilyId, client_type AS ClientType,
                          rotated_at AS RotatedAt, revoked_at AS RevokedAt, expires_at AS ExpiresAt
                """, new { Hash = hash, Now = now }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);

            if (current is null)
            {
                current = await connection.QuerySingleOrDefaultAsync<TokenRow>(new CommandDefinition("""
                    SELECT id AS Id, user_id AS UserId, family_id AS FamilyId, client_type AS ClientType,
                           rotated_at AS RotatedAt, revoked_at AS RevokedAt, expires_at AS ExpiresAt
                    FROM refresh_tokens WHERE token_hash = @Hash
                    """, new { Hash = hash }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);

                if (current is null || current.RevokedAt is not null || DbTime.ToOffset(current.ExpiresAt) <= now)
                {
                    return await CommitAsync(new RefreshRotation(RefreshOutcome.Invalid, Guid.Empty, Guid.Empty, null)).ConfigureAwait(false);
                }

                var rotatedAgo = now - DbTime.ToOffset(current.RotatedAt!.Value);
                if (rotatedAgo > TimeSpan.FromSeconds(options.Value.RefreshReuseGraceSeconds))
                {
                    await RevokeFamilyAsync(current.FamilyId, now, cancellationToken).ConfigureAwait(false);
                    return await CommitAsync(new RefreshRotation(RefreshOutcome.ReuseDetected, current.UserId, current.FamilyId, null)).ConfigureAwait(false);
                }
                // Within the grace period (parallel requests): issue another token in the same family.
            }

            var client = current.ClientType == "web" ? ClientType.Web : ClientType.Mobile;
            var (newToken, newId) = await InsertAsync(current.UserId, current.FamilyId, client, userAgent, now, cancellationToken).ConfigureAwait(false);
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE refresh_tokens SET replaced_by = @NewId WHERE id = @Id AND replaced_by IS NULL",
                new { NewId = newId, current.Id }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);

            return await CommitAsync(new RefreshRotation(RefreshOutcome.Rotated, current.UserId, current.FamilyId, newToken)).ConfigureAwait(false);
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync().ConfigureAwait(false);
            }
        }

        async Task<RefreshRotation> CommitAsync(RefreshRotation result)
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }

            return result;
        }
    }

    public Task RevokeFamilyAsync(Guid sessionFamilyId, DateTimeOffset now, CancellationToken cancellationToken) =>
        ExecuteAsync("UPDATE refresh_tokens SET revoked_at = @Now WHERE family_id = @FamilyId AND revoked_at IS NULL",
            new { FamilyId = sessionFamilyId, Now = now }, cancellationToken);

    public Task RevokeFamilyOfTokenAsync(string refreshToken, DateTimeOffset now, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE refresh_tokens SET revoked_at = @Now
            WHERE revoked_at IS NULL AND family_id = (SELECT family_id FROM refresh_tokens WHERE token_hash = @Hash)
            """, new { Hash = Hash(refreshToken), Now = now }, cancellationToken);

    public Task RevokeAllForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        ExecuteAsync("UPDATE refresh_tokens SET revoked_at = @Now WHERE user_id = @UserId AND revoked_at IS NULL",
            new { UserId = userId, Now = now }, cancellationToken);

    private async Task<(IssuedToken Token, Guid Id)> InsertAsync(Guid userId, Guid familyId, ClientType client, string? userAgent,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var value = Base64Url(RandomNumberGenerator.GetBytes(32));
        var expires = now.AddDays(options.Value.RefreshTokenDays);
        var id = Guid.CreateVersion7(now);

        await ExecuteAsync("""
            INSERT INTO refresh_tokens (id, user_id, family_id, client_type, token_hash, user_agent, created_at, expires_at)
            VALUES (@Id, @UserId, @FamilyId, @ClientType, @Hash, @UserAgent, @Now, @ExpiresAt)
            """, new
        {
            Id = id,
            UserId = userId,
            FamilyId = familyId,
            ClientType = client == ClientType.Web ? "web" : "mobile",
            Hash = Hash(value),
            UserAgent = userAgent is { Length: > 300 } ? userAgent[..300] : userAgent,
            Now = now,
            ExpiresAt = expires,
        }, cancellationToken).ConfigureAwait(false);

        return (new IssuedToken(value, expires), id);
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed record TokenRow(Guid Id, Guid UserId, Guid FamilyId, string ClientType,
        DateTime? RotatedAt, DateTime? RevokedAt, DateTime ExpiresAt);
}
