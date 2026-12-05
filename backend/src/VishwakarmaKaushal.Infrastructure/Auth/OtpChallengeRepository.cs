using Dapper;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Users;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Auth;

public sealed class OtpChallengeRepository(DbSession session) : IOtpChallengeRepository
{
    public async Task<OtpChallenge?> GetLatestAsync(PhoneNumber phone, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id AS Id, code_hash AS CodeHash, attempts AS Attempts,
                   created_at AS CreatedAt, expires_at AS ExpiresAt, consumed_at AS ConsumedAt
            FROM otp_challenges
            WHERE phone_e164 = @Phone
            ORDER BY created_at DESC
            LIMIT 1
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var row = await connection.QuerySingleOrDefaultAsync<Row>(
            new CommandDefinition(sql, new { Phone = phone.E164 }, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null
            ? null
            : OtpChallenge.Restore(row.Id, phone, row.CodeHash, row.Attempts,
                DbTime.ToOffset(row.CreatedAt), DbTime.ToOffset(row.ExpiresAt), DbTime.ToOffset(row.ConsumedAt));
    }

    public async Task<int> CountCreatedSinceAsync(PhoneNumber phone, DateTimeOffset since, CancellationToken cancellationToken)
    {
        const string sql = "SELECT count(*) FROM otp_challenges WHERE phone_e164 = @Phone AND created_at >= @Since";
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { Phone = phone.E164, Since = since }, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    public async Task AddAsync(OtpChallenge challenge, string? requestIp, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        const string sql = """
            INSERT INTO otp_challenges (id, phone_e164, code_hash, attempts, expires_at, created_at, request_ip)
            VALUES (@Id, @Phone, @CodeHash, 0, @ExpiresAt, @CreatedAt, @RequestIp::inet)
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            challenge.Id,
            Phone = challenge.Phone.E164,
            challenge.CodeHash,
            challenge.ExpiresAt,
            challenge.CreatedAt,
            RequestIp = System.Net.IPAddress.TryParse(requestIp, out var ip) ? ip.ToString() : null,
        }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task<bool> SaveVerificationAsync(OtpChallenge challenge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(challenge);
        // "consumed_at IS NULL" makes consumption a compare-and-set: only one request can use a code.
        const string sql = """
            UPDATE otp_challenges SET attempts = @Attempts, consumed_at = @ConsumedAt
            WHERE id = @Id AND consumed_at IS NULL
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            challenge.Id,
            challenge.Attempts,
            challenge.ConsumedAt,
        }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows == 1;
    }

    private sealed record Row(Guid Id, string CodeHash, short Attempts, DateTime CreatedAt, DateTime ExpiresAt, DateTime? ConsumedAt);
}
