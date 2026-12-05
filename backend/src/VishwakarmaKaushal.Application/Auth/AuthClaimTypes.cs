namespace VishwakarmaKaushal.Application.Auth;

/// <summary>Claims in our access tokens. Roles and permissions are deliberately not included (resolved server-side).</summary>
public static class AuthClaimTypes
{
    public const string UserId = "sub";
    public const string SessionFamilyId = "sid";
    public const string SecurityStamp = "sstamp";
}
