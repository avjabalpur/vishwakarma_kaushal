namespace VishwakarmaKaushal.Application.Auth;

/// <summary>Role codes with rules of their own. Access is always decided by permission, never by these names.</summary>
public static class Roles
{
    /// <summary>The only role that manages roles and changes settings. Locked, and at least one active user always holds it.</summary>
    public const string SuperAdmin = "super_admin";
}
