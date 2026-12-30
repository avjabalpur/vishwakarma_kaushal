using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Auth;

/// <summary>Who may call what. The lists come from the running API, so a new endpoint is checked without a new test.</summary>
public sealed partial class AccessRulesTests(ApiFactory factory)
{
    /// <summary>Everything that works without signing in. Adding an endpoint here must be a decision, not an accident.</summary>
    private static readonly string[] Public =
    [
        "GET announcements", "GET categories", "GET provider-services/{id:guid}", "GET providers/featured",
        "GET providers/search", "GET providers/{id:guid}/availability", "GET providers/{id:guid}/photo",
        "GET providers/{id:guid}/portfolio/{fileId:guid}", "GET providers/{id:guid}/profile", "GET providers/{id:guid}/reviews",
        "GET regions", "GET settings", "POST auth/logout", "POST auth/otp/request", "POST auth/otp/verify", "POST auth/refresh",
        "POST promo-links/{code}/scan",
    ];

    private readonly World _world = new(factory);

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteValue();

    private IReadOnlyList<(HttpMethod Method, string Route, bool Anonymous)> Endpoints() =>
    [
        .. factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.TrimStart('/').StartsWith("api/v1/", StringComparison.Ordinal) == true)
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods, (e, method) => (HttpMethod.Parse(method),
                e.RoutePattern.RawText!.TrimStart('/')["api/v1/".Length..].TrimEnd('/'),
                e.Metadata.GetMetadata<IAllowAnonymous>() is not null || e.Metadata.GetMetadata<IAuthorizeData>() is null)),
    ];

    private static string Path(string route) => RouteValue().Replace(route, m => m.Value.Contains("guid", StringComparison.Ordinal)
        ? Guid.NewGuid().ToString() : m.Value.Contains("date", StringComparison.Ordinal) ? World.Day(1) : "unknown");

    /// <summary>Calls every endpoint and returns those that did not answer with the expected status.</summary>
    private static async Task<List<string>> NotAnsweringAsync(HttpStatusCode expected, ApiUser user, IEnumerable<(HttpMethod Method, string Route, bool)> endpoints)
    {
        var wrong = new List<string>();
        foreach (var (method, route, _) in endpoints)
        {
            var status = (await user.SendAsync(method, Path(route), method == HttpMethod.Get ? null : new { })).Status;
            if (status == HttpStatusCode.UnsupportedMediaType) // takes a file, not JSON
            {
                using var form = new MultipartFormDataContent { { new StringContent("x"), "note" } };
                status = (await user.SendAsync(method, Path(route), form)).Status;
            }

            if (status != expected) wrong.Add($"{method} {route}: {(int)status}");
        }

        return wrong;
    }

    [Fact]
    public void Only_the_listed_endpoints_are_public() =>
        Assert.Equal(string.Join("\n", Public.Order(StringComparer.Ordinal)),
            string.Join("\n", Endpoints().Where(e => e.Anonymous).Select(e => $"{e.Method} {e.Route}").Order(StringComparer.Ordinal)));

    [Fact]
    public async Task Everything_else_needs_a_sign_in() =>
        Assert.Empty(await NotAnsweringAsync(HttpStatusCode.Unauthorized, _world.Nobody, Endpoints().Where(e => !e.Anonymous)));

    [Fact]
    public async Task Customers_and_professionals_cannot_use_any_admin_endpoint()
    {
        var admin = Endpoints().Where(e => e.Route.StartsWith("admin/", StringComparison.Ordinal)).ToList();
        Assert.True(admin.Count > 80, $"Only {admin.Count} admin endpoints were found.");

        Assert.Empty(await NotAnsweringAsync(HttpStatusCode.Forbidden, (await _world.CustomerAsync()).User, admin));
        Assert.Empty(await NotAnsweringAsync(HttpStatusCode.Forbidden, (await _world.ProfessionalAsync()).User, admin));
    }

    [Fact]
    public async Task An_admin_cannot_do_what_only_the_super_admin_may()
    {
        var admin = await _world.AdminAsync();
        var person = await _world.SignInAsync();
        var superAdmin = await _world.SuperAdminAsync();

        await admin.RefusedAsync(HttpStatusCode.Forbidden, null, HttpMethod.Put, $"admin/users/{person.Id}/roles", new { roles = new[] { "admin" } });
        await admin.RefusedAsync(HttpStatusCode.Forbidden, null, HttpMethod.Put, $"admin/users/{admin.Id}/roles", new { roles = new[] { "super_admin" } });
        await admin.RefusedAsync(HttpStatusCode.Forbidden, null, HttpMethod.Post, "admin/roles", new { code = "helper", name = "Helper" });
        await admin.RefusedAsync(HttpStatusCode.Forbidden, null, HttpMethod.Put, "admin/settings/commission.due_days", new { value = 9, version = 1 });
        await admin.RefusedAsync(HttpStatusCode.Forbidden, "admin.super_admin_only", HttpMethod.Post, $"admin/users/{superAdmin.Id}/block");
    }

    [Fact]
    public async Task The_last_super_admin_cannot_be_removed()
    {
        var superAdmin = await _world.SuperAdminAsync();

        var result = await superAdmin.SendAsync(HttpMethod.Put, $"admin/users/{superAdmin.Id}/roles", new { roles = new[] { "admin" } });

        Assert.Equal(HttpStatusCode.Conflict, result.Status);
        await superAdmin.GetAsync("admin/roles");
    }

    [Fact]
    public async Task Losing_the_admin_role_works_at_once()
    {
        var admin = await _world.AdminAsync();
        await admin.GetAsync("admin/stats");

        await (await _world.SuperAdminAsync()).PutAsync($"admin/users/{admin.Id}/roles", new { roles = new[] { "customer" } });

        var status = (await admin.SendAsync(HttpMethod.Get, "admin/stats")).Status;
        Assert.True(status is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized, $"got {status}");
    }

    [Fact]
    public async Task Nobody_can_see_or_change_someone_elses_booking()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, professional);
        var stranger = (await _world.CustomerAsync()).User;
        var otherProfessional = (await _world.ProfessionalAsync()).User;

        foreach (var user in new[] { stranger, otherProfessional })
        {
            await user.RefusedAsync(HttpStatusCode.NotFound, "booking.not_found", HttpMethod.Get, $"bookings/{booking}");
            await user.RefusedAsync(HttpStatusCode.NotFound, "booking.not_found", $"bookings/{booking}/cancel", new { reason = "Not mine" });
        }

        await otherProfessional.RefusedAsync(HttpStatusCode.NotFound, "booking.not_found", $"bookings/{booking}/accept", new { timeSlot = "10-12" });
        await otherProfessional.RefusedAsync(HttpStatusCode.NotFound, "booking.not_found", $"bookings/{booking}/payments", new { amountPaise = 100_00, method = "cash" });
        await otherProfessional.RefusedAsync(HttpStatusCode.NotFound, null, $"bookings/{booking}/review", new { rating = 1 });
        // The professional cannot answer for the customer.
        await professional.User.RefusedAsync(HttpStatusCode.NotFound, "booking.not_found", $"bookings/{booking}/cancel", new { reason = "Pretending" });
    }
}
