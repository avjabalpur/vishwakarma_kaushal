using System.Text.Json;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Notifications;

/// <summary>An in-app notification. The apps render the text from Type + Data in the user's language.</summary>
public sealed record NotificationDto(Guid Id, string Type, JsonElement Data, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

public sealed record NotificationList(IReadOnlyList<NotificationDto> Items, int Page, int PageSize, long TotalCount, int UnreadCount);

public interface INotificationRepository
{
    Task<(IReadOnlyList<NotificationDto> Items, long TotalCount)> ListAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken ct);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct);

    /// <summary>Marks one of the user's notifications read; false when it is not theirs.</summary>
    Task<bool> MarkReadAsync(Guid userId, Guid notificationId, DateTimeOffset now, CancellationToken ct);

    Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
}

public static class NotificationErrors
{
    public static readonly Error NotFound = Error.NotFound("notification.not_found", "Notification not found.");
}

/// <summary>The signed-in user's notifications (any role). Always scoped to the current user.</summary>
public sealed class NotificationFeed(INotificationRepository repository, ICurrentUser currentUser, IClock clock)
{
    public async Task<NotificationList> ListAsync(bool unreadOnly, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(page);
        var userId = currentUser.RequireUserId();
        var (items, total) = await repository.ListAsync(userId, unreadOnly, page, ct).ConfigureAwait(false);
        var unread = await repository.CountUnreadAsync(userId, ct).ConfigureAwait(false);
        return new NotificationList(items, page.Page, page.PageSize, total, unread);
    }

    public async Task<Result> MarkReadAsync(Guid id, CancellationToken ct) =>
        await repository.MarkReadAsync(currentUser.RequireUserId(), id, clock.UtcNow, ct).ConfigureAwait(false)
            ? Result.Success()
            : NotificationErrors.NotFound;

    public Task MarkAllReadAsync(CancellationToken ct) => repository.MarkAllReadAsync(currentUser.RequireUserId(), clock.UtcNow, ct);
}
