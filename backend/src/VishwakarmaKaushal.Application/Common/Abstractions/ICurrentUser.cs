namespace VishwakarmaKaushal.Application.Common.Abstractions;

/// <summary>The signed-in user of the current request, taken from the validated access token.</summary>
public interface ICurrentUser
{
    /// <summary>Null when the request is anonymous.</summary>
    Guid? UserId { get; }

    /// <summary>The refresh-token family (one login on one device) the access token belongs to.</summary>
    Guid? SessionFamilyId { get; }

    Guid RequireUserId() => UserId ?? throw new InvalidOperationException("This operation requires a signed-in user.");
}
