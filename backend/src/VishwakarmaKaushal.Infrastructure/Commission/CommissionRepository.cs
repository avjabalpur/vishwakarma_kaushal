using Dapper;
using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Providers;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Commission;

public sealed class CommissionRepository(DbSession session) : ICommissionRepository
{
    public async Task ChargeAsync(CommissionCharge charge, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(charge);
        var p = new
        {
            charge.BookingId,
            charge.ProviderId,
            charge.AccountType,
            charge.BasePaise,
            charge.RateBps,
            charge.MinPaise,
            charge.MaxPaise,
            charge.AmountPaise,
            DueOn = charge.DueOn.ToDateTime(TimeOnly.MinValue),
            OfferCredit = -charge.OfferCreditPaise,
            ReferralCredit = -charge.ReferralCreditPaise,
            Delta = charge.AmountPaise - charge.OfferCreditPaise - charge.ReferralCreditPaise,
            charge.Now,
            Commission = LedgerKinds.Commission,
            OfferKind = LedgerKinds.OfferCredit,
            ReferralKind = LedgerKinds.ReferralCredit,
        };

        if (charge.BasePaise > 0)
        {
            await ExecuteAsync("""
                INSERT INTO booking_commissions (booking_id, provider_id, account_type, base_paise, rate_bps, min_paise, max_paise,
                                                 amount_paise, due_on, created_at)
                VALUES (@BookingId, @ProviderId, @AccountType, @BasePaise, @RateBps, @MinPaise, @MaxPaise, @AmountPaise, @DueOn::date, @Now)
                """, p, ct).ConfigureAwait(false);
        }

        if (charge.AmountPaise > 0)
        {
            await ExecuteAsync("""
                INSERT INTO provider_ledger (provider_id, kind, amount_paise, booking_id, due_on, created_at)
                VALUES (@ProviderId, @Commission, @AmountPaise, @BookingId, @DueOn::date, @Now)
                """, p, ct).ConfigureAwait(false);
        }

        if (charge.OfferCreditPaise > 0)
        {
            await ExecuteAsync("""
                INSERT INTO provider_ledger (provider_id, kind, amount_paise, booking_id, created_at)
                VALUES (@ProviderId, @OfferKind, @OfferCredit, @BookingId, @Now)
                """, p, ct).ConfigureAwait(false);
        }

        if (charge.ReferralCreditPaise > 0)
        {
            await ExecuteAsync("""
                INSERT INTO provider_ledger (provider_id, kind, amount_paise, booking_id, created_at)
                VALUES (@ProviderId, @ReferralKind, @ReferralCredit, @BookingId, @Now)
                """, p, ct).ConfigureAwait(false);
        }

        if (p.Delta != 0)
        {
            await ExecuteAsync("UPDATE providers SET commission_balance_paise = commission_balance_paise + @Delta WHERE id = @ProviderId",
                p, ct).ConfigureAwait(false);
        }
    }

    public async Task<CommissionStandingRow?> GetStandingAsync(Guid providerId, DateOnly today, bool forUpdate, CancellationToken ct)
    {
        // Payments and credits pay the oldest commission first, so what is unpaid is the newest commission adding up to
        // the balance; the oldest of those sets the next due date.
        var rows = await QueryAsync<StandingRow>($"""
            SELECT p.id AS ProviderId, p.user_id AS UserId, p.account_type AS AccountType, p.commission_balance_paise AS BalancePaise,
                   p.commission_blocked_at AS BlockedAt, p.commission_warned_due_on AS WarnedDueOn,
                   COALESCE((SELECT sum(l.amount_paise) FROM provider_ledger l
                             WHERE l.provider_id = p.id AND l.kind = 'commission' AND l.due_on >= @Today::date), 0) AS NotYetDuePaise,
                   o.due_on AS OldestDueOn,
                   p.commission_balance_paise - COALESCE((SELECT sum(l.amount_paise) FROM provider_ledger l
                             WHERE l.provider_id = p.id AND l.kind = 'commission' AND l.due_on > o.due_on), 0) AS DueByOldestPaise
            FROM providers p
            LEFT JOIN LATERAL (
              SELECT c.due_on FROM (
                SELECT due_on, sum(amount_paise) OVER (ORDER BY created_at DESC, id DESC) AS cum
                FROM provider_ledger WHERE provider_id = p.id AND kind = 'commission') c
              WHERE p.commission_balance_paise > 0 AND c.cum >= p.commission_balance_paise
              ORDER BY c.cum LIMIT 1) o ON true
            WHERE p.id = @ProviderId
            {(forUpdate ? "FOR UPDATE OF p" : "")}
            """, new { ProviderId = providerId, Today = today.ToDateTime(TimeOnly.MinValue) }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0].ToModel();
    }

    public async Task<IReadOnlyList<Guid>> ListToCheckAsync(CancellationToken ct) =>
        await QueryAsync<Guid>("""
            SELECT id FROM providers
            WHERE commission_balance_paise > 0 OR commission_blocked_at IS NOT NULL
            ORDER BY id
            """, new { }, ct).ConfigureAwait(false);

    public Task SetBlockedAsync(Guid providerId, DateTimeOffset? blockedAt, CancellationToken ct) =>
        ExecuteAsync("UPDATE providers SET commission_blocked_at = @BlockedAt WHERE id = @ProviderId",
            new { ProviderId = providerId, BlockedAt = blockedAt }, ct);

    public Task SetWarnedAsync(Guid providerId, DateOnly dueOn, CancellationToken ct) =>
        ExecuteAsync("UPDATE providers SET commission_warned_due_on = @DueOn::date WHERE id = @ProviderId",
            new { ProviderId = providerId, DueOn = dueOn.ToDateTime(TimeOnly.MinValue) }, ct);

    public async Task<bool> IsBlockedAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM providers WHERE id = @ProviderId AND commission_blocked_at IS NOT NULL)",
            new { ProviderId = providerId }, ct).ConfigureAwait(false))[0];

    private static readonly Dictionary<string, string> LedgerColumns = new()
    {
        ["createdAt"] = "l.created_at",
        ["amount"] = "l.amount_paise",
    };

    public async Task<PagedResult<LedgerEntry>> ListEntriesAsync(Guid providerId, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<EntryRow>($$"""
            SELECT l.id AS Id, l.kind AS Kind, l.amount_paise AS AmountPaise, l.booking_id AS BookingId, b.code AS BookingCode,
                   l.due_on AS DueOn, l.method AS Method, l.reference AS Reference, l.paid_on AS PaidOn, l.reason AS Reason,
                   COALESCE(u.display_name, u.phone_e164) AS RecordedByName, l.created_at AS CreatedAt, count(*) OVER () AS Total
            FROM provider_ledger l
            LEFT JOIN bookings b ON b.id = l.booking_id
            LEFT JOIN users u ON u.id = l.recorded_by
            WHERE l.provider_id = @ProviderId
              AND (@Search::text IS NULL OR b.code ILIKE @Search OR l.reason ILIKE @Search OR l.reference ILIKE @Search)
            ORDER BY {{SqlSort.OrderBy(list.Sort, LedgerColumns, "l.created_at DESC, l.id DESC", "l.id DESC")}}
            OFFSET @Skip LIMIT @Take
            """, new { ProviderId = providerId, Search = SqlSort.Contains(list.Search), page.Skip, Take = page.PageSize }, ct)
            .ConfigureAwait(false);
        return new PagedResult<LedgerEntry>(rows.Select(r => r.ToModel()).ToList(), page.Page, page.PageSize,
            rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<BookingPlatformFee?> GetBookingFeeAsync(Guid bookingId, CancellationToken ct)
    {
        var rows = await QueryAsync<FeeRow>("""
            SELECT c.base_paise AS BasePaise, c.rate_bps AS RateBps, c.amount_paise AS AmountPaise, c.due_on AS DueOn,
                   COALESCE((SELECT -sum(amount_paise) FROM provider_ledger WHERE booking_id = @Id AND kind = 'offer_credit'), 0) AS OfferCreditPaise,
                   COALESCE((SELECT -sum(amount_paise) FROM provider_ledger WHERE booking_id = @Id AND kind = 'referral_credit'), 0) AS ReferralCreditPaise,
                   c.booking_id IS NOT NULL AS Charged
            FROM (SELECT 1) one
            LEFT JOIN booking_commissions c ON c.booking_id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        var r = rows[0];
        if (!r.Charged && r.OfferCreditPaise == 0 && r.ReferralCreditPaise == 0) return null;
        return new BookingPlatformFee(r.BasePaise ?? 0, r.RateBps ?? 0, r.AmountPaise ?? 0, r.DueOn is { } d ? DateOnly.FromDateTime(d) : null,
            r.OfferCreditPaise, r.ReferralCreditPaise);
    }

    private sealed class StandingRow
    {
        public Guid ProviderId { get; set; }
        public Guid UserId { get; set; }
        public string AccountType { get; set; } = "";
        public long BalancePaise { get; set; }
        public long NotYetDuePaise { get; set; }
        public DateTime? OldestDueOn { get; set; }
        public long? DueByOldestPaise { get; set; }
        public DateTime? BlockedAt { get; set; }
        public DateTime? WarnedDueOn { get; set; }

        public CommissionStandingRow ToModel() =>
            new(ProviderId, UserId, AccountType, BalancePaise, NotYetDuePaise, OldestDueOn is { } o ? DateOnly.FromDateTime(o) : null,
                DueByOldestPaise ?? 0, DbTime.ToOffset(BlockedAt), WarnedDueOn is { } w ? DateOnly.FromDateTime(w) : null);
    }

    private sealed class EntryRow
    {
        public Guid Id { get; set; }
        public string Kind { get; set; } = "";
        public long AmountPaise { get; set; }
        public Guid? BookingId { get; set; }
        public string? BookingCode { get; set; }
        public DateTime? DueOn { get; set; }
        public string? Method { get; set; }
        public string? Reference { get; set; }
        public DateTime? PaidOn { get; set; }
        public string? Reason { get; set; }
        public string? RecordedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public long Total { get; set; }

        public LedgerEntry ToModel() =>
            new(Id, Kind, AmountPaise, BookingId, BookingCode, DueOn is { } d ? DateOnly.FromDateTime(d) : null, Method, Reference,
                PaidOn is { } p ? DateOnly.FromDateTime(p) : null, Reason, RecordedByName, DbTime.ToOffset(CreatedAt));
    }

    private sealed class FeeRow
    {
        public long? BasePaise { get; set; }
        public int? RateBps { get; set; }
        public long? AmountPaise { get; set; }
        public DateTime? DueOn { get; set; }
        public long OfferCreditPaise { get; set; }
        public long ReferralCreditPaise { get; set; }
        public bool Charged { get; set; }
    }

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();
    }

    private async Task<int> ExecuteAsync(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false);
    }
}
