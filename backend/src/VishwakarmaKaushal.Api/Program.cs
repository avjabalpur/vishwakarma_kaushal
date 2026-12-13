using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Endpoints;
using VishwakarmaKaushal.Api.OpenApi;
using VishwakarmaKaushal.Application;
using VishwakarmaKaushal.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration, builder.Environment)
    .AddApiAuthentication(builder.Configuration)
    .AddProblemDetails()
    .AddApiDocumentation();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .WithHeaders("Content-Type", "Authorization", TokenCookies.ClientHeader)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .AllowCredentials()));

// Per-IP limit on OTP endpoints (SMS-cost abuse and brute force); per-phone limits are enforced by the handlers.
var otpPerMinute = builder.Configuration.GetValue("RateLimiting:OtpRequestsPerMinutePerIp", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.OtpRateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = otpPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Apply pending database migrations (and development seeds) before accepting any request. A failure stops the API.
await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseCookieCsrfProtection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.UseApiDocumentation(); // /swagger and /openapi/v1.json
}

app.MapHealthEndpoints();

var api = app.MapGroup("/api/v1");
api.MapAuthEndpoints();
api.MapMeEndpoints();
api.MapAdminEndpoints();
api.MapCatalogEndpoints();
api.MapProviderEndpoints();
api.MapVerificationEndpoints();
api.MapNotificationEndpoints();
api.MapSettingsEndpoints();
api.MapAnnouncementEndpoints();
api.MapPromotionEndpoints();
api.MapReferralEndpoints();
api.MapOfferEndpoints();
api.MapCustomerEndpoints();
api.MapBookingEndpoints();
api.MapReviewEndpoints();
api.MapFeedbackEndpoints();

await app.RunAsync();

/// <summary>Entry point; public so integration tests can host the API with WebApplicationFactory.</summary>
public partial class Program;
