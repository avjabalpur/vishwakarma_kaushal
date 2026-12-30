using Dapper;
using VishwakarmaKaushal.Application.Addresses;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Customers;

public sealed class AddressRepository(DbSession session) : IAddressRepository
{
    private const string Point = "CASE WHEN @Latitude IS NULL THEN NULL ELSE ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography END";

    public async Task<IReadOnlyList<AddressDto>> ListAsync(Guid userId, CancellationToken ct) =>
        await QueryAsync<AddressDto>("""
            SELECT a.id AS Id, a.label AS Label, a.line1 AS Line1, a.line2 AS Line2, a.landmark AS Landmark, a.locality AS Locality,
                   a.pincode AS Pincode, a.region_id AS RegionId, a.city AS City, rhi.name AS CityNameHi, a.state AS State,
                   ST_Y(a.location::geometry) AS Latitude, ST_X(a.location::geometry) AS Longitude, a.is_default AS IsDefault
            FROM addresses a
            LEFT JOIN region_translations rhi ON rhi.region_id = a.region_id AND rhi.locale = 'hi'
            WHERE a.user_id = @UserId AND a.deleted_at IS NULL
            ORDER BY a.is_default DESC, a.created_at DESC
            """, new { UserId = userId }, ct).ConfigureAwait(false);

    public Task LockOwnerAsync(Guid userId, CancellationToken ct) =>
        QueryAsync<Guid>("SELECT id FROM users WHERE id = @UserId FOR NO KEY UPDATE", new { UserId = userId }, ct);

    public async Task<int> CountAsync(Guid userId, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT count(*)::int FROM addresses WHERE user_id = @UserId AND deleted_at IS NULL",
            new { UserId = userId }, ct).ConfigureAwait(false))[0];

    public async Task<AddressCity?> GetLiveCityAsync(Guid regionId, CancellationToken ct) =>
        // The state is the nearest 'state' ancestor of the city.
        (await QueryAsync<AddressCity>("""
            WITH RECURSIVE up AS (
              SELECT id, parent_id, kind, 0 AS depth FROM regions WHERE id = @Id AND kind = 'city' AND operating_status = 'live'
              UNION ALL
              SELECT r.id, r.parent_id, r.kind, up.depth + 1 FROM regions r JOIN up ON r.id = up.parent_id WHERE up.depth < 5
            )
            SELECT (SELECT t.name FROM region_translations t WHERE t.region_id = @Id AND t.locale = 'en') AS City,
                   COALESCE((SELECT t.name FROM up JOIN region_translations t ON t.region_id = up.id AND t.locale = 'en'
                             WHERE up.kind = 'state' ORDER BY up.depth LIMIT 1), '') AS State
            WHERE EXISTS (SELECT 1 FROM up WHERE up.depth = 0)
            """, new { Id = regionId }, ct).ConfigureAwait(false)).FirstOrDefault();

    public Task CreateAsync(Guid id, Guid userId, AddressInput input, AddressCity city, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync($"""
            INSERT INTO addresses (id, user_id, label, line1, line2, landmark, locality, city, state, pincode, region_id, location,
                                   is_default, created_at, updated_at)
            VALUES (@Id, @UserId, @Label, @Line1, @Line2, @Landmark, @Locality, @City, @State, @Pincode, @RegionId, {Point},
                    false, @Now, @Now)
            """, Parameters(id, userId, input, city, now), ct);

    public async Task<bool> UpdateAsync(Guid id, Guid userId, AddressInput input, AddressCity city, CancellationToken ct) =>
        await ExecuteCountAsync($"""
            UPDATE addresses SET label = @Label, line1 = @Line1, line2 = @Line2, landmark = @Landmark, locality = @Locality,
                   city = @City, state = @State, pincode = @Pincode, region_id = @RegionId, location = {Point}
            WHERE id = @Id AND user_id = @UserId AND deleted_at IS NULL
            """, Parameters(id, userId, input, city, DateTimeOffset.UtcNow), ct).ConfigureAwait(false) > 0;

    public async Task<bool> DeleteAsync(Guid id, Guid userId, DateTimeOffset now, CancellationToken ct) =>
        await ExecuteCountAsync("""
            UPDATE addresses SET deleted_at = @Now, is_default = false WHERE id = @Id AND user_id = @UserId AND deleted_at IS NULL
            """, new { Id = id, UserId = userId, Now = now }, ct).ConfigureAwait(false) > 0;

    public Task SetDefaultAsync(Guid id, Guid userId, CancellationToken ct) =>
        // Clear first: the unique index allows only one default per user at any moment.
        ExecuteAsync("""
            UPDATE addresses SET is_default = false WHERE user_id = @UserId AND is_default AND id <> @Id;
            UPDATE addresses SET is_default = true WHERE id = @Id AND user_id = @UserId AND deleted_at IS NULL;
            """, new { Id = id, UserId = userId }, ct);

    public Task EnsureDefaultAsync(Guid userId, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE addresses SET is_default = true
            WHERE id = (SELECT id FROM addresses WHERE user_id = @UserId AND deleted_at IS NULL ORDER BY created_at DESC LIMIT 1)
              AND NOT EXISTS (SELECT 1 FROM addresses WHERE user_id = @UserId AND deleted_at IS NULL AND is_default)
            """, new { UserId = userId }, ct);

    private static object Parameters(Guid id, Guid userId, AddressInput input, AddressCity city, DateTimeOffset now) => new
    {
        Id = id,
        UserId = userId,
        input.Label,
        input.Line1,
        input.Line2,
        input.Landmark,
        input.Locality,
        input.Pincode,
        input.RegionId,
        input.Latitude,
        input.Longitude,
        city.City,
        city.State,
        Now = now,
    };

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken ct) =>
        await ExecuteCountAsync(sql, parameters, ct).ConfigureAwait(false);

    private async Task<int> ExecuteCountAsync(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false);
    }
}
