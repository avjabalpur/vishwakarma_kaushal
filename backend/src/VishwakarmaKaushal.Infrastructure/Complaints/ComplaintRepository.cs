using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Complaints;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Complaints;

public sealed class ComplaintRepository(DbSession session) : IComplaintRepository
{
    public async Task<(Guid CustomerId, bool WasAccepted, string Code)?> LockBookingAsync(Guid bookingId, CancellationToken ct)
    {
        var rows = await QueryAsync<BookingRow>("""
            SELECT customer_id AS CustomerId, confirmed_at IS NOT NULL AS WasAccepted, code AS Code
            FROM bookings WHERE id = @Id FOR UPDATE
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].CustomerId, rows[0].WasAccepted, rows[0].Code);
    }

    public async Task<bool> HasOpenAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM complaints WHERE booking_id = @Id AND status IN ('open', 'in_review'))",
            new { Id = bookingId }, ct).ConfigureAwait(false))[0];

    public Task AddAsync(Guid id, Guid bookingId, Guid raisedBy, string reason, string description, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO complaints (id, booking_id, raised_by, reason, description, created_at, updated_at)
            VALUES (@Id, @BookingId, @RaisedBy, @Reason, @Description, @Now, @Now)
            """, new { Id = id, BookingId = bookingId, RaisedBy = raisedBy, Reason = reason, Description = description, Now = now }, ct);

    public async Task<IReadOnlyList<BookingComplaint>> ListForBookingAsync(Guid bookingId, Guid raisedBy, CancellationToken ct) =>
        (await QueryAsync<Row>("""
            SELECT id AS Id, reason AS Reason, description AS Description, status AS Status, resolution_note AS ResolutionNote,
                   created_at AS CreatedAt, resolved_at AS ResolvedAt
            FROM complaints WHERE booking_id = @BookingId AND raised_by = @RaisedBy
            ORDER BY created_at DESC
            """, new { BookingId = bookingId, RaisedBy = raisedBy }, ct).ConfigureAwait(false))
        .Select(r => new BookingComplaint(r.Id, r.Reason, r.Description, r.Status, r.ResolutionNote, DbTime.ToOffset(r.CreatedAt),
            DbTime.ToOffset(r.ResolvedAt))).ToList();

    private static readonly Dictionary<string, string> AdminColumns = new()
    {
        ["createdAt"] = "x.created_at",
        ["resolvedAt"] = "x.resolved_at",
        ["code"] = "b.code",
    };

    public async Task<PagedResult<AdminComplaint>> ListForAdminAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<Row>($$"""
            SELECT x.id AS Id, x.booking_id AS BookingId, b.code AS BookingCode, b.status AS BookingStatus,
                   COALESCE(en.name, c.slug) AS ServiceNameEn, COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi,
                   x.reason AS Reason, x.description AS Description, x.status AS Status,
                   cu.display_name AS CustomerName, cu.phone_e164 AS CustomerPhone,
                   COALESCE(p.business_name, pu.display_name) AS ProviderName, pu.phone_e164 AS ProviderPhone,
                   COALESCE(au.display_name, au.phone_e164) AS AssignedToName, x.resolution_note AS ResolutionNote,
                   COALESCE(ru.display_name, ru.phone_e164) AS ResolvedByName, x.resolved_at AS ResolvedAt, x.created_at AS CreatedAt,
                   count(*) OVER () AS Total
            FROM complaints x
            JOIN bookings b ON b.id = x.booking_id
            JOIN users cu ON cu.id = x.raised_by
            JOIN providers p ON p.id = b.provider_id
            JOIN users pu ON pu.id = p.user_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            LEFT JOIN users au ON au.id = x.assigned_to
            LEFT JOIN users ru ON ru.id = x.resolved_by
            WHERE (@Status::text IS NULL OR x.status = @Status)
              AND (@Search::text IS NULL OR b.code = upper(@Code) OR x.description ILIKE @Search
                   OR cu.display_name ILIKE @Search OR pu.display_name ILIKE @Search OR p.business_name ILIKE @Search
                   OR cu.phone_e164 LIKE @Digits OR pu.phone_e164 LIKE @Digits)
            ORDER BY {{SqlSort.OrderBy(list.Sort, AdminColumns, "x.created_at DESC, x.id", "x.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { Status = status, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), Code = list.Search, page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new AdminComplaint(r.Id, r.BookingId, r.BookingCode, r.BookingStatus, r.ServiceNameEn, r.ServiceNameHi,
            r.Reason, r.Description, r.Status, r.CustomerName, r.CustomerPhone, r.ProviderName, r.ProviderPhone, r.AssignedToName,
            r.ResolutionNote, r.ResolvedByName, DbTime.ToOffset(r.ResolvedAt), DbTime.ToOffset(r.CreatedAt))).ToList();
        return new PagedResult<AdminComplaint>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<ComplaintState?> LockAsync(Guid id, CancellationToken ct) =>
        (await QueryAsync<Row>("""
            SELECT x.id AS Id, x.booking_id AS BookingId, b.code AS BookingCode, x.raised_by AS RaisedBy, x.status AS Status
            FROM complaints x JOIN bookings b ON b.id = x.booking_id
            WHERE x.id = @Id
            FOR UPDATE OF x
            """, new { Id = id }, ct).ConfigureAwait(false))
        .Select(r => new ComplaintState(r.Id, r.BookingId, r.BookingCode, r.RaisedBy, r.Status)).FirstOrDefault();

    public Task UpdateAsync(Guid id, string status, string? note, Guid adminId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE complaints
            SET status = @Status,
                assigned_to = COALESCE(assigned_to, @AdminId),
                resolution_note = COALESCE(@Note, resolution_note),
                resolved_by = CASE WHEN @Status IN ('resolved', 'rejected') THEN @AdminId END,
                resolved_at = CASE WHEN @Status IN ('resolved', 'rejected') THEN @Now END
            WHERE id = @Id
            """, new { Id = id, Status = status, Note = note, AdminId = adminId, Now = now }, ct);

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

    private sealed class BookingRow
    {
        public Guid CustomerId { get; set; }
        public bool WasAccepted { get; set; }
        public string Code { get; set; } = "";
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid BookingId { get; set; }
        public string BookingCode { get; set; } = "";
        public string BookingStatus { get; set; } = "";
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Description { get; set; } = "";
        public string Status { get; set; } = "";
        public Guid RaisedBy { get; set; }
        public string? CustomerName { get; set; }
        public string CustomerPhone { get; set; } = "";
        public string? ProviderName { get; set; }
        public string ProviderPhone { get; set; } = "";
        public string? AssignedToName { get; set; }
        public string? ResolutionNote { get; set; }
        public string? ResolvedByName { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public long Total { get; set; }
    }
}
