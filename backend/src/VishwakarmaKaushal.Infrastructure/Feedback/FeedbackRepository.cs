using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Feedback;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Feedback;

public sealed class FeedbackRepository(DbSession session) : IFeedbackRepository
{
    public Task AddAsync(NewFeedback feedback, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        return ExecuteAsync("""
            INSERT INTO app_feedback (id, user_id, kind, message, source, created_at, updated_at)
            VALUES (@Id, @UserId, @Kind, @Message, @Source, @Now, @Now)
            """, new { feedback.Id, feedback.UserId, feedback.Kind, feedback.Message, feedback.Source, feedback.Now }, ct);
    }

    public async Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct)
    {
        // Locks the person's row so messages sent at once cannot pass the limit together.
        await QueryAsync<Guid>("SELECT id FROM users WHERE id = @UserId FOR NO KEY UPDATE", new { UserId = userId }, ct).ConfigureAwait(false);
        return (await QueryAsync<int>("SELECT count(*)::int FROM app_feedback WHERE user_id = @UserId AND created_at > @Since",
            new { UserId = userId, Since = since }, ct).ConfigureAwait(false))[0];
    }

    public async Task<PagedResult<MyFeedback>> ListForUserAsync(Guid userId, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<FeedbackRow>($$"""
            SELECT id AS Id, kind AS Kind, message AS Message, source AS Source, status AS Status, admin_reply AS AdminReply,
                   replied_at AS RepliedAt, created_at AS CreatedAt, updated_at AS UpdatedAt, count(*) OVER () AS Total
            FROM app_feedback
            WHERE user_id = @UserId AND (@Search::text IS NULL OR message ILIKE @Search OR admin_reply ILIKE @Search)
            ORDER BY {{SqlSort.OrderBy(list.Sort, OwnColumns, "created_at DESC, id", "id")}}
            OFFSET @Skip LIMIT @Take
            """, new { UserId = userId, Search = SqlSort.Contains(list.Search), page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new MyFeedback(r.Id, r.Kind, r.Message, r.Source, r.Status, r.AdminReply,
            DbTime.ToOffset(r.RepliedAt), DbTime.ToOffset(r.CreatedAt))).ToList();
        return new PagedResult<MyFeedback>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    private static readonly Dictionary<string, string> OwnColumns = new()
    {
        ["createdAt"] = "created_at",
        ["repliedAt"] = "replied_at",
    };

    private static readonly Dictionary<string, string> AdminColumns = new()
    {
        ["createdAt"] = "f.created_at",
        ["repliedAt"] = "f.replied_at",
    };

    public async Task<PagedResult<AdminFeedback>> ListForAdminAsync(string? status, string? kind, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<FeedbackRow>($$"""
            SELECT f.id AS Id, f.kind AS Kind, f.message AS Message, f.source AS Source, f.status AS Status,
                   f.admin_reply AS AdminReply, f.replied_at AS RepliedAt, COALESCE(ru.display_name, ru.phone_e164) AS RepliedByName,
                   f.user_id AS UserId, u.display_name AS UserName, u.phone_e164 AS UserPhone,
                   f.created_at AS CreatedAt, f.updated_at AS UpdatedAt, count(*) OVER () AS Total
            FROM app_feedback f
            JOIN users u ON u.id = f.user_id
            LEFT JOIN users ru ON ru.id = f.replied_by
            WHERE (@Status::text IS NULL OR f.status = @Status) AND (@Kind::text IS NULL OR f.kind = @Kind)
              AND (@Search::text IS NULL OR f.message ILIKE @Search OR u.display_name ILIKE @Search OR u.phone_e164 LIKE @Digits)
            ORDER BY {{SqlSort.OrderBy(list.Sort, AdminColumns, "f.created_at DESC, f.id", "f.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { Status = status, Kind = kind, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new AdminFeedback(r.Id, r.Kind, r.Message, r.Source, r.Status, r.AdminReply,
            DbTime.ToOffset(r.RepliedAt), r.RepliedByName, r.UserId, r.UserName, r.UserPhone, DbTime.ToOffset(r.CreatedAt),
            DbTime.ToOffset(r.UpdatedAt))).ToList();
        return new PagedResult<AdminFeedback>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<FeedbackForUpdate?> LockAsync(Guid id, CancellationToken ct)
    {
        var rows = await QueryAsync<FeedbackRow>("""
            SELECT id AS Id, user_id AS UserId, source AS Source, status AS Status, admin_reply AS AdminReply
            FROM app_feedback WHERE id = @Id FOR UPDATE
            """, new { Id = id }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return new FeedbackForUpdate(r.Id, r.UserId, r.Source, r.Status, r.AdminReply);
    }

    public Task UpdateAsync(FeedbackUpdate update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);
        return ExecuteAsync("""
            UPDATE app_feedback
            SET status = @Status,
                admin_reply = COALESCE(@Reply, admin_reply),
                replied_by = CASE WHEN @Reply::text IS NULL THEN replied_by ELSE @AdminId END,
                replied_at = CASE WHEN @Reply::text IS NULL THEN replied_at ELSE @Now END,
                updated_by = @AdminId,
                updated_at = @Now
            WHERE id = @Id
            """, new { update.Id, update.Status, update.Reply, update.AdminId, update.Now }, ct);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    private sealed class FeedbackRow
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Kind { get; set; } = "";
        public string Message { get; set; } = "";
        public string Source { get; set; } = "";
        public string Status { get; set; } = "";
        public string? AdminReply { get; set; }
        public DateTime? RepliedAt { get; set; }
        public string? RepliedByName { get; set; }
        public string? UserName { get; set; }
        public string UserPhone { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public long Total { get; set; }
    }
}
