using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Auth;

public sealed class SignInTests(ApiFactory factory)
{
    private readonly World _world = new(factory);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_wrong_code_or_number_does_not_sign_in()
    {
        await _world.Nobody.RefusedAsync(HttpStatusCode.BadRequest, "auth.otp_invalid", "auth/otp/verify", new { phone = World.NewPhone(), code = "010102" });
        await _world.Nobody.RefusedAsync(HttpStatusCode.BadRequest, "phone.invalid", "auth/otp/request", new { phone = "12345" });
        await _world.Nobody.RefusedAsync(HttpStatusCode.BadRequest, "auth.referral_unknown", "auth/otp/request",
            new { phone = World.NewPhone(), referralCode = "ZZZZZZ" });
    }

    [Fact]
    public async Task A_second_code_too_soon_is_refused()
    {
        var phone = World.NewPhone();
        await _world.Nobody.PostAsync("auth/otp/request", new { phone });

        await _world.Nobody.RefusedAsync(HttpStatusCode.TooManyRequests, "auth.otp_resend_too_soon", "auth/otp/request", new { phone });
    }

    [Fact]
    public async Task Signing_in_again_opens_the_same_account()
    {
        var phone = World.NewPhone();
        var first = await _world.Nobody.PostAsync("auth/otp/verify", new { phone, code = World.Otp });
        var second = await _world.Nobody.PostAsync("auth/otp/verify", new { phone = $"+91 {phone}", code = World.Otp });

        Assert.True(first.GetProperty("isNewUser").GetBoolean());
        Assert.False(second.GetProperty("isNewUser").GetBoolean());
        Assert.Equal(first.Id("userId"), second.Id("userId"));
    }

    [Fact]
    public async Task A_refresh_token_is_exchanged_for_a_new_one()
    {
        var login = await _world.Nobody.PostAsync("auth/otp/verify", new { phone = World.NewPhone(), code = World.Otp });
        var renewed = await _world.Nobody.PostAsync("auth/refresh", new { refreshToken = login.Text("refreshToken") });

        Assert.NotEqual(login.Text("refreshToken"), renewed.Text("refreshToken"));
        await new ApiUser(factory.CreateClient(), renewed.Text("accessToken")).GetAsync("me");
        await _world.Nobody.RefusedAsync(HttpStatusCode.Unauthorized, "auth.refresh_invalid", "auth/refresh", new { refreshToken = "made-up" });
    }

    [Fact]
    public async Task A_blocked_person_is_signed_out_and_cannot_come_back()
    {
        var phone = World.NewPhone();
        var user = await _world.SignInAsync(phone);
        await user.GetAsync("me");

        await (await _world.SuperAdminAsync()).PostAsync($"admin/users/{user.Id}/block");

        var status = (await user.SendAsync(HttpMethod.Get, "me")).Status;
        Assert.True(status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden, $"got {status}");
        await _world.Nobody.RefusedAsync(HttpStatusCode.Forbidden, "auth.account_blocked", "auth/otp/verify", new { phone, code = World.Otp });
    }

    [Fact]
    public async Task The_website_gets_cookies_that_scripts_cannot_read_and_no_tokens()
    {
        using var browser = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/otp/verify")
        {
            Content = JsonContent.Create(new { phone = World.NewPhone(), code = World.Otp }),
        };
        request.Headers.Add("X-VK-Client", "web");
        using var login = await browser.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookies = login.Headers.GetValues("Set-Cookie").ToList();
        Assert.Equal(2, cookies.Count);
        Assert.All(cookies, c => Assert.Contains("httponly", c, StringComparison.OrdinalIgnoreCase));
        var body = await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct);
        Assert.True(body.IsEmpty("accessToken"));
        Assert.True(body.IsEmpty("refreshToken"));

        // Reading works with the cookie; a change sent by another site (without our header) does not.
        using var me = await browser.GetAsync("/api/v1/me", Ct);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var forged = await browser.PutAsJsonAsync("/api/v1/me", new { displayName = "Forged", preferredLocale = "en" }, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
    }
}
