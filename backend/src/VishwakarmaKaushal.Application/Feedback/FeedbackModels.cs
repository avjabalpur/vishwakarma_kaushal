using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Feedback;

/// <summary>What the message is: general feedback, a suggestion to improve the platform, or a complaint about it.</summary>
public static class FeedbackKinds
{
    public const string Feedback = "feedback";
    public const string Suggestion = "suggestion";
    public const string Complaint = "complaint";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Feedback, Suggestion, Complaint };
}

/// <summary>Where it was sent from, so the answer links back there: the website or the professional panel.</summary>
public static class FeedbackSources
{
    public const string Website = "website";
    public const string ProviderPanel = "provider_panel";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Website, ProviderPanel };
}

/// <summary>open → in_review → resolved / closed; an admin can set any of them.</summary>
public static class FeedbackStatuses
{
    public const string Open = "open";
    public const string InReview = "in_review";
    public const string Resolved = "resolved";
    public const string Closed = "closed";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Open, InReview, Resolved, Closed };
}

public static class FeedbackRules
{
    public const int MaxMessageLength = 2000;
    public const int MaxReplyLength = 2000;
}

/// <summary>Kind: feedback, suggestion or complaint. Message: up to 2000 characters. Source: website or provider_panel.</summary>
public sealed record FeedbackInput(string? Kind, string? Message, string? Source);

/// <summary>Status: open, in_review, resolved or closed. Reply: optional answer the sender sees (replaces an earlier one).</summary>
public sealed record FeedbackResponseInput(string? Status, string? Reply);

/// <summary>One of the signed-in person's own messages, with the admin's answer when there is one.</summary>
public sealed record MyFeedback(
    Guid Id,
    string Kind,
    string Message,
    string Source,
    string Status,
    string? AdminReply,
    DateTimeOffset? RepliedAt,
    DateTimeOffset CreatedAt);

/// <summary>A message in the admin list, with who sent it.</summary>
public sealed record AdminFeedback(
    Guid Id,
    string Kind,
    string Message,
    string Source,
    string Status,
    string? AdminReply,
    DateTimeOffset? RepliedAt,
    string? RepliedByName,
    Guid UserId,
    string? UserName,
    string UserPhone,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record NewFeedback(Guid Id, Guid UserId, string Kind, string Message, string Source, DateTimeOffset Now);

/// <summary>The fields an admin's answer needs.</summary>
public sealed record FeedbackForUpdate(Guid Id, Guid UserId, string Source, string Status, string? AdminReply);

public sealed record FeedbackUpdate(Guid Id, string Status, string? Reply, Guid AdminId, DateTimeOffset Now);

public static class FeedbackErrors
{
    public static readonly Error NotFound = Error.NotFound("feedback.not_found", "Feedback not found.");

    public static readonly Error Invalid = Error.Validation(
        "feedback.invalid", "Choose feedback, suggestion or complaint and write your message (up to 2000 characters).");

    public static readonly Error DailyLimit = Error.TooManyRequests(
        "feedback.daily_limit", "You have sent a lot of feedback today. Please try again tomorrow.");

    public static readonly Error InvalidResponse = Error.Validation(
        "feedback.invalid_response", "Choose a status; keep the reply under 2000 characters.");

    public static readonly Error NoChange = Error.Validation("feedback.no_change", "Change the status or write a reply.");
}

public interface IFeedbackRepository
{
    Task AddAsync(NewFeedback feedback, CancellationToken ct);

    /// <summary>How many messages the person sent since <paramref name="since"/>. Locks the person until the transaction ends.</summary>
    Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct);

    /// <summary>The person's own messages, newest first.</summary>
    Task<PagedResult<MyFeedback>> ListForUserAsync(Guid userId, ListQuery list, PageRequest page, CancellationToken ct);

    /// <summary>All messages, newest first. Status and kind filter when given.</summary>
    Task<PagedResult<AdminFeedback>> ListForAdminAsync(string? status, string? kind, ListQuery list, PageRequest page, CancellationToken ct);

    /// <summary>The message locked for update; null when it does not exist.</summary>
    Task<FeedbackForUpdate?> LockAsync(Guid id, CancellationToken ct);

    /// <summary>Sets the status, and the reply when given (who replied and when).</summary>
    Task UpdateAsync(FeedbackUpdate update, CancellationToken ct);
}
