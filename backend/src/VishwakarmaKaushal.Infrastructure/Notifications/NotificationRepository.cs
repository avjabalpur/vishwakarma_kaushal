using System.Text.Json;
using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Notifications;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Notifications;

public sealed class NotificationRepository(DbSession session) : INotificationRepository
{
    public async Task<(IReadOnlyList<NotificationDto> Items, long TotalCount)> ListAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(page);
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        var rows = (await connection.QueryAsync<Row>(new CommandDefinition("""
            SELECT id AS Id, type AS Type, data::text AS Data, created_at AS CreatedAt, read_at AS ReadAt, count(*) OVER () AS TotalCount
            FROM notifications
            WHERE user_id = @UserId AND (NOT @UnreadOnly OR read_at IS NULL)
            ORDER BY created_at DESC
            OFFSET @Skip LIMIT @Take
            """, new { UserId = userId, UnreadOnly = unreadOnly, page.Skip, Take = page.PageSize }, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();

        var items = rows.Select(r =>
        {
            using var document = JsonDocument.Parse(r.Data);
            return new NotificationDto(r.Id, r.Type, document.RootElement.Clone(), DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.ReadAt));
        }).ToList();
        return (items, rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    public async Task<int> CountUnreadAsync(Guid userId, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT count(*)::int FROM notifications WHERE user_id = @UserId AND read_at IS NULL",
            new { UserId = userId }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    public async Task<bool> MarkReadAsync(Guid userId, Guid notificationId, DateTimeOffset now, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        var found = await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            WITH target AS (SELECT id FROM notifications WHERE id = @Id AND user_id = @UserId),
                 marked AS (UPDATE notifications SET read_at = @Now WHERE id IN (SELECT id FROM target) AND read_at IS NULL)
            SELECT count(*)::int FROM target
            """, new { Id = notificationId, UserId = userId, Now = now }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
        return found > 0;
    }

    public async Task MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE notifications SET read_at = @Now WHERE user_id = @UserId AND read_at IS NULL",
            new { UserId = userId, Now = now }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = "";
        public string Data { get; set; } = "{}";
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public long TotalCount { get; set; }
    }
}
