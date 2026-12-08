using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Infrastructure.Auth;

namespace VishwakarmaKaushal.Api.Auth;

/// <summary>
/// JWT bearer authentication for web (token from the httpOnly cookie) and mobile (Authorization header),
/// a security-stamp check on every request, and one authorization policy per permission.
/// </summary>
internal static class ApiAuthentication
{
    private const string PolicyPrefix = "permission:";

    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CookieSettings>().Bind(configuration.GetSection(CookieSettings.SectionName));
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtSigningKeys, IOptions<JwtSettings>, IOptions<CookieSettings>>((options, keys, jwt, cookies) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = keys.SecurityKey,
                    ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = AuthClaimTypes.UserId,
                };
                options.Events = new JwtBearerEvents
                {
                    // Web: the access token arrives in the httpOnly cookie when there is no Authorization header.
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Token)
                            && context.Request.Cookies.TryGetValue(cookies.Value.AccessCookieName, out var token))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    },
                    // Instant revocation: blocked users and tokens with an old security stamp are rejected.
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal!;
                        if (!Guid.TryParse(principal.FindFirst(AuthClaimTypes.UserId)?.Value, out var userId)
                            || !Guid.TryParse(principal.FindFirst(AuthClaimTypes.SecurityStamp)?.Value, out var stamp))
                        {
                            context.Fail("Token is missing required claims.");
                            return;
                        }

                        var cache = context.HttpContext.RequestServices.GetRequiredService<IUserAccessCache>();
                        var access = await cache.GetAsync(userId, context.HttpContext.RequestAborted).ConfigureAwait(false);
                        if (access is null || !access.IsActive || access.SecurityStamp != stamp)
                        {
                            context.Fail("Session is no longer valid.");
                            return;
                        }

                        context.HttpContext.Items[typeof(UserAccess)] = access;
                    },
                };
            });

        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddAuthorizationBuilder().AddPermissionPolicies();
        return services;
    }

    /// <summary>Requires the signed-in user to hold <paramref name="permission"/> (through any of their roles).</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(PolicyPrefix + permission);

    /// <summary>For endpoints open to everyone that show more to some users: does the caller hold <paramref name="permission"/>?</summary>
    public static async Task<bool> HasPermissionAsync(this HttpContext http, string permission) =>
        http.User.Identity?.IsAuthenticated == true
        && (await http.RequestServices.GetRequiredService<IAuthorizationService>().AuthorizeAsync(http.User, http, PolicyPrefix + permission)
            .ConfigureAwait(false)).Succeeded;

    private static AuthorizationBuilder AddPermissionPolicies(this AuthorizationBuilder builder)
    {
        foreach (var permission in Permissions.All)
        {
            builder.AddPolicy(PolicyPrefix + permission, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permission)));
        }

        return builder;
    }
}

internal sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

/// <summary>Grants a permission requirement when the user's cached permissions contain it.</summary>
internal sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.Resource is HttpContext http
            && http.Items[typeof(UserAccess)] is UserAccess access
            && access.Permissions.Contains(requirement.Permission, StringComparer.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
