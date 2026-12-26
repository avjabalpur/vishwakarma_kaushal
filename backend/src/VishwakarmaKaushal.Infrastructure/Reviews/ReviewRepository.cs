using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Reviews;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Reviews;

public sealed class ReviewRepository(DbSession session) : IReviewRepository
{
    public async Task<ReviewableBooking?> GetBookingAsync(Guid bookingId, CancellationToken ct)
    {
        var rows = await QueryAsync<BookingRow>("""
            SELECT b.id AS Id, b.code AS Code, b.status AS Status, b.customer_id AS CustomerId, b.provider_id AS ProviderId,
                   p.user_id AS ProviderUserId, b.completed_at AS CompletedAt
            FROM bookings b
            JOIN providers p ON p.id = b.provider_id
            WHERE b.id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return new ReviewableBooking(r.Id, r.Code, r.Status, r.CustomerId, r.ProviderId, r.ProviderUserId, DbTime.ToOffset(r.CompletedAt));
    }

    public async Task<bool> AddAsync(NewReview review, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(review);
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        var inserted = await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO reviews (id, booking_id, customer_id, provider_id, author, rating, comment, created_at, updated_at)
            VALUES (@Id, @BookingId, @CustomerId, @ProviderId, @Author, @Rating, @Comment, @Now, @Now)
            ON CONFLICT ON CONSTRAINT ux_reviews_booking_author DO NOTHING
            """, new
        {
            review.Id,
            review.BookingId,
            review.CustomerId,
            review.ProviderId,
            review.Author,
            Rating = (short)review.Rating,
            review.Comment,
            review.Now,
        }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
        return inserted == 1;
    }

    public Task RefreshRatingsAsync(Guid providerId, Guid customerId, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE providers p
            SET rating_avg = COALESCE(s.avg, 0), rating_count = s.count
            FROM (SELECT round(avg(rating), 2) AS avg, count(*)::int AS count
                  FROM reviews WHERE provider_id = @ProviderId AND author = 'customer' AND status = 'published') s
            WHERE p.id = @ProviderId;
            UPDATE users u
            SET customer_rating_avg = COALESCE(s.avg, 0), customer_rating_count = s.count
            FROM (SELECT round(avg(rating), 2) AS avg, count(*)::int AS count
                  FROM reviews WHERE customer_id = @CustomerId AND author = 'provider' AND status = 'published') s
            WHERE u.id = @CustomerId;
            """, new { ProviderId = providerId, CustomerId = customerId }, ct);

    public async Task<IReadOnlyList<BookingReview>> GetForBookingAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<BookingReviewRow>("""
            SELECT id AS Id, author AS Author, rating::int AS Rating, comment AS Comment, status AS Status, created_at AS CreatedAt
            FROM reviews WHERE booking_id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false))
            .Select(r => new BookingReview(r.Id, r.Author, r.Rating, r.Comment, r.Status, DbTime.ToOffset(r.CreatedAt))).ToList();

    public async Task<(decimal Avg, int Count)> GetProviderRatingAsync(Guid providerId, CancellationToken ct)
    {
        var rows = await QueryAsync<RatingRow>(
            "SELECT rating_avg AS Avg, rating_count AS Count FROM providers WHERE id = @Id", new { Id = providerId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? (0m, 0) : (rows[0].Avg, rows[0].Count);
    }

    public async Task<(decimal Avg, int Count)> GetCustomerRatingAsync(Guid customerId, CancellationToken ct)
    {
        var rows = await QueryAsync<RatingRow>(
            "SELECT customer_rating_avg AS Avg, customer_rating_count AS Count FROM users WHERE id = @Id", new { Id = customerId }, ct)
            .ConfigureAwait(false);
        return rows.Count == 0 ? (0m, 0) : (rows[0].Avg, rows[0].Count);
    }

    public async Task<PagedResult<ProviderReview>?> ListForProviderAsync(Guid providerId, SortRequest? sort, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(page);
        var exists = (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM providers WHERE id = @Id AND status = 'approved')",
            new { Id = providerId }, ct).ConfigureAwait(false))[0];
        if (!exists) return null;

        // Only the customer's first name is shown publicly.
        var rows = await QueryAsync<ProviderReviewRow>($$"""
            SELECT r.id AS Id, r.rating::int AS Rating, r.comment AS Comment,
                   NULLIF(split_part(btrim(cu.display_name), ' ', 1), '') AS ReviewerName,
                   COALESCE(en.name, c.slug) AS ServiceNameEn, COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi,
                   r.created_at AS CreatedAt, count(*) OVER () AS Total
            FROM reviews r
            JOIN bookings b ON b.id = r.booking_id
            JOIN users cu ON cu.id = r.customer_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE r.provider_id = @ProviderId AND r.author = 'customer' AND r.status = 'published'
            ORDER BY {{SqlSort.OrderBy(sort, PublicColumns, "r.created_at DESC, r.id", "r.created_at DESC, r.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { ProviderId = providerId, page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new ProviderReview(r.Id, r.Rating, r.Comment, r.ReviewerName, r.ServiceNameEn, r.ServiceNameHi,
            DbTime.ToOffset(r.CreatedAt))).ToList();
        return new PagedResult<ProviderReview>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    private static readonly Dictionary<string, string> PublicColumns = new()
    {
        ["createdAt"] = "r.created_at",
        ["rating"] = "r.rating",
    };

    private static readonly Dictionary<string, string> AdminColumns = new()
    {
        ["createdAt"] = "r.created_at",
        ["rating"] = "r.rating",
    };

    public async Task<PagedResult<AdminReview>> ListForAdminAsync(string? status, string? author, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<AdminReviewRow>($$"""
            SELECT r.id AS Id, r.booking_id AS BookingId, b.code AS BookingCode, r.author AS Author, r.rating::int AS Rating,
                   r.comment AS Comment, r.status AS Status, r.hidden_reason AS HiddenReason, r.hidden_at AS HiddenAt,
                   COALESCE(hu.display_name, hu.phone_e164) AS HiddenByName, cu.display_name AS CustomerName,
                   r.provider_id AS ProviderId, pu.display_name AS ProviderName,
                   COALESCE(en.name, c.slug) AS ServiceNameEn, COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi,
                   r.created_at AS CreatedAt, count(*) OVER () AS Total
            FROM reviews r
            JOIN bookings b ON b.id = r.booking_id
            JOIN users cu ON cu.id = r.customer_id
            JOIN providers p ON p.id = r.provider_id
            JOIN users pu ON pu.id = p.user_id
            LEFT JOIN users hu ON hu.id = r.hidden_by
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE (@Status::text IS NULL OR r.status = @Status) AND (@Author::text IS NULL OR r.author = @Author)
              AND (@Search::text IS NULL OR r.comment ILIKE @Search OR b.code = upper(@Code) OR cu.display_name ILIKE @Search
                   OR pu.display_name ILIKE @Search OR p.business_name ILIKE @Search)
            ORDER BY {{SqlSort.OrderBy(list.Sort, AdminColumns, "r.created_at DESC, r.id", "r.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { Status = status, Author = author, Search = SqlSort.Contains(list.Search), Code = list.Search, page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new AdminReview(r.Id, r.BookingId, r.BookingCode, r.Author, r.Rating, r.Comment, r.Status, r.HiddenReason,
            DbTime.ToOffset(r.HiddenAt), r.HiddenByName, r.CustomerName, r.ProviderId, r.ProviderName, r.ServiceNameEn, r.ServiceNameHi,
            DbTime.ToOffset(r.CreatedAt))).ToList();
        return new PagedResult<AdminReview>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<ModeratedReview?> LockAsync(Guid reviewId, CancellationToken ct)
    {
        var rows = await QueryAsync<ModeratedRow>("""
            SELECT id AS Id, status AS Status, customer_id AS CustomerId, provider_id AS ProviderId, hidden_reason AS HiddenReason
            FROM reviews WHERE id = @Id FOR UPDATE
            """, new { Id = reviewId }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return new ModeratedReview(r.Id, r.Status, r.CustomerId, r.ProviderId, r.HiddenReason);
    }

    public Task HideAsync(Guid reviewId, string reason, Guid adminId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE reviews SET status = 'hidden', hidden_reason = @Reason, hidden_by = @AdminId, hidden_at = @Now, updated_at = @Now
            WHERE id = @Id
            """, new { Id = reviewId, Reason = reason, AdminId = adminId, Now = now }, ct);

    public Task RestoreAsync(Guid reviewId, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE reviews SET status = 'published', hidden_reason = NULL, hidden_by = NULL, hidden_at = NULL WHERE id = @Id
            """, new { Id = reviewId }, ct);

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
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Status { get; set; } = "";
        public Guid CustomerId { get; set; }
        public Guid ProviderId { get; set; }
        public Guid ProviderUserId { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    private sealed class BookingReviewRow
    {
        public Guid Id { get; set; }
        public string Author { get; set; } = "";
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }

    private sealed class RatingRow
    {
        public decimal Avg { get; set; }
        public int Count { get; set; }
    }

    private sealed class ProviderReviewRow
    {
        public Guid Id { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public string? ReviewerName { get; set; }
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public long Total { get; set; }
    }

    private sealed class AdminReviewRow
    {
        public Guid Id { get; set; }
        public Guid BookingId { get; set; }
        public string BookingCode { get; set; } = "";
        public string Author { get; set; } = "";
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public string Status { get; set; } = "";
        public string? HiddenReason { get; set; }
        public DateTime? HiddenAt { get; set; }
        public string? HiddenByName { get; set; }
        public string? CustomerName { get; set; }
        public Guid ProviderId { get; set; }
        public string? ProviderName { get; set; }
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public long Total { get; set; }
    }

    private sealed class ModeratedRow
    {
        public Guid Id { get; set; }
        public string Status { get; set; } = "";
        public Guid CustomerId { get; set; }
        public Guid ProviderId { get; set; }
        public string? HiddenReason { get; set; }
    }
}
