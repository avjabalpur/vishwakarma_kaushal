using Dapper;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Domain.Users;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Auth;

public sealed class UserRepository(DbSession session) : IUserRepository
{
    private const string SelectAccount = """
        SELECT id AS Id, phone_e164 AS PhoneE164, display_name AS DisplayName,
               preferred_locale AS PreferredLocale, status AS Status, security_stamp AS SecurityStamp,
               -- The user's city: their own choice, else the city they work in as a professional.
               COALESCE(home_region_id, (SELECT p.base_region_id FROM providers p WHERE p.user_id = users.id)) AS HomeRegionId,
               onboarded_at IS NOT NULL AS IsOnboarded
        FROM users
        """;

    public Task<UserAccount?> GetByPhoneAsync(PhoneNumber phone, CancellationToken cancellationToken) =>
        QueryAccountAsync($"{SelectAccount} WHERE phone_e164 = @Phone AND status <> 'deleted'", new { Phone = phone.E164 }, cancellationToken);

    public Task<UserAccount?> GetByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        QueryAccountAsync($"{SelectAccount} WHERE id = @Id", new { Id = userId }, cancellationToken);

    public async Task<UserAccount> CreateCustomerAsync(PhoneNumber phone, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(phone);
        // ON CONFLICT: two first logins for the same number at the same moment end up with one account.
        const string sql = """
            INSERT INTO users (id, phone_e164, created_at, updated_at)
            VALUES (@Id, @Phone, @Now, @Now)
            ON CONFLICT (phone_e164) WHERE status <> 'deleted' DO NOTHING;

            INSERT INTO user_roles (user_id, role_code)
            SELECT id, 'customer' FROM users WHERE phone_e164 = @Phone AND status <> 'deleted'
            ON CONFLICT (user_id, role_code) DO NOTHING;
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql,
            new { Id = Guid.CreateVersion7(now), Phone = phone.E164, Now = now },
            session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);

        return await GetByPhoneAsync(phone, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The user could not be created.");
    }

    public async Task RecordLoginAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE users SET last_login_at = @Now WHERE id = @Id",
            new { Id = userId, Now = now }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    public async Task UpdateSettingsAsync(Guid userId, string displayName, string preferredLocale, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE users SET display_name = @Name, preferred_locale = @Locale WHERE id = @Id",
            new { Id = userId, Name = displayName, Locale = preferredLocale }, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    public async Task<UserAccess?> GetAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.status AS Status, u.security_stamp AS SecurityStamp,
                   COALESCE(array_agg(DISTINCT ur.role_code) FILTER (WHERE ur.role_code IS NOT NULL), '{}') AS Roles,
                   COALESCE(array_agg(DISTINCT rp.permission_code) FILTER (WHERE rp.permission_code IS NOT NULL), '{}') AS Permissions
            FROM users u
            LEFT JOIN user_roles ur ON ur.user_id = u.id
            LEFT JOIN role_permissions rp ON rp.role_code = ur.role_code
            WHERE u.id = @Id
            GROUP BY u.id
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var row = await connection.QuerySingleOrDefaultAsync<AccessRow>(
            new CommandDefinition(sql, new { Id = userId }, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return row is null ? null : new UserAccess(userId, row.Status, row.SecurityStamp, row.Roles, row.Permissions);
    }

    public async Task RotateSecurityStampAsync(Guid userId, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE users SET security_stamp = gen_random_uuid() WHERE id = @Id",
            new { Id = userId }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    private async Task<UserAccount?> QueryAccountAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.QuerySingleOrDefaultAsync<UserAccount>(
            new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }

    // A class with setters (not a positional record): Dapper's constructor mapping cannot match PostgreSQL
    // array columns (reported as System.Array) to string[], while property assignment converts them correctly.
    private sealed class AccessRow
    {
        public string Status { get; set; } = string.Empty;

        public Guid SecurityStamp { get; set; }

        public string[] Roles { get; set; } = [];

        public string[] Permissions { get; set; } = [];
    }
}
