using Npgsql;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Seeding;

public sealed class DevelopmentSeedTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Development_admin_is_seeded_with_every_permission()
    {
        _ = factory.Services; // starting the host runs migrations and development seeds
        var ct = TestContext.Current.CancellationToken;

        await using var dataSource = NpgsqlDataSource.Create(ApiFactory.ConnectionString);
        await using var command = dataSource.CreateCommand("""
            SELECT
              (SELECT count(*) FROM permissions) AS all_permissions,
              (SELECT count(DISTINCT rp.permission_code)
                 FROM users u
                 JOIN user_roles ur ON ur.user_id = u.id
                 JOIN role_permissions rp ON rp.role_code = ur.role_code
                WHERE u.phone_e164 = '+919999999999' AND u.status = 'active') AS admin_permissions
            """);
        await using var reader = await command.ExecuteReaderAsync(ct);
        Assert.True(await reader.ReadAsync(ct));

        var all = reader.GetInt64(0);
        Assert.True(all > 0);
        Assert.Equal(all, reader.GetInt64(1));
    }

    [Fact]
    public async Task Regions_are_seeded_and_cities_are_live_in_development()
    {
        _ = factory.Services;
        var ct = TestContext.Current.CancellationToken;

        await using var dataSource = NpgsqlDataSource.Create(ApiFactory.ConnectionString);
        await using var command = dataSource.CreateCommand("""
            SELECT count(*) FILTER (WHERE kind = 'state'),
                   count(*) FILTER (WHERE kind = 'city'),
                   count(*) FILTER (WHERE kind = 'city' AND center IS NOT NULL AND operating_status <> 'live')
            FROM regions
            """);
        await using var reader = await command.ExecuteReaderAsync(ct);
        Assert.True(await reader.ReadAsync(ct));

        Assert.Equal(36, reader.GetInt64(0));   // 28 states + 8 union territories
        Assert.True(reader.GetInt64(1) >= 26);
        Assert.Equal(0, reader.GetInt64(2));    // the development seed opens every city that has a location
    }
}
