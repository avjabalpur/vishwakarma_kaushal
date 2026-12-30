using System.Net;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Admin;

public sealed class AdminSettingsTests(ApiFactory factory)
{
    private const string Setting = "admin/settings/customer.max_open_requests";
    private readonly World _world = new(factory);

    [Fact]
    public async Task Two_admins_cannot_overwrite_each_others_change()
    {
        var admin = await _world.SuperAdminAsync();
        var seen = await World.VersionAsync(admin, "customer.max_open_requests");
        await using var changed = await _world.SettingAsync("customer.max_open_requests", 7);

        await admin.RefusedAsync(HttpStatusCode.Conflict, "settings.changed", HttpMethod.Put, Setting, new { value = 8, version = seen });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    [InlineData("many")]
    public async Task A_value_outside_the_limits_is_refused(object value)
    {
        var admin = await _world.SuperAdminAsync();

        await admin.RefusedAsync(HttpStatusCode.BadRequest, "settings.invalid_value", HttpMethod.Put, Setting,
            new { value, version = await World.VersionAsync(admin, "customer.max_open_requests") });
    }

    [Fact]
    public async Task Admin_actions_are_written_to_the_audit_log()
    {
        var admin = await _world.SuperAdminAsync();
        var user = await _world.SignInAsync();
        await admin.PostAsync($"admin/users/{user.Id}/block");

        var audit = await admin.GetAsync("admin/audit?pageSize=50");

        Assert.Contains(user.Id.ToString(), audit.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_role_can_never_be_given_the_super_admins_permissions()
    {
        var admin = await _world.SuperAdminAsync();

        var result = await admin.SendAsync(HttpMethod.Post, "admin/roles",
            new { code = "sneaky", name = "Sneaky", permissions = new[] { "users.view", "users.roles.manage" } });

        Assert.Equal("admin.reserved_permission", result.ErrorCode);
    }
}
