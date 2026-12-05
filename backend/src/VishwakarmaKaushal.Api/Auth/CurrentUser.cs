using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Api.Auth;

/// <summary>Reads the signed-in user from the validated access token of the current request.</summary>
internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId => Read(AuthClaimTypes.UserId);

    public Guid? SessionFamilyId => Read(AuthClaimTypes.SessionFamilyId);

    private Guid? Read(string claimType)
    {
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        return Guid.TryParse(principal.FindFirst(claimType)?.Value, out var value) ? value : null;
    }
}
