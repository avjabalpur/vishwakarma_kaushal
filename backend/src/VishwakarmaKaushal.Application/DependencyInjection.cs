using Microsoft.Extensions.DependencyInjection;
using VishwakarmaKaushal.Application.Auth.Logout;
using VishwakarmaKaushal.Application.Auth.RefreshSession;
using VishwakarmaKaushal.Application.Auth.RequestOtp;
using VishwakarmaKaushal.Application.Auth.VerifyOtp;
using VishwakarmaKaushal.Application.Users.GetMe;

namespace VishwakarmaKaushal.Application;

public static class DependencyInjection
{
    /// <summary>Registers use-case handlers (one scoped class per use case).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<RequestOtpHandler>();
        services.AddScoped<VerifyOtpHandler>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<LogoutEverywhereHandler>();
        services.AddScoped<GetMeHandler>();
        return services;
    }
}
