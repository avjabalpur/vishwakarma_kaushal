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

    /// <summary>SQL: ledger entry <c>l</c> has not been reversed (a reversed entry no longer counts towards what is due).</summary>
    private const string NotReversed = "NOT EXISTS (SELECT 1 FROM provider_ledger rv WHERE rv.reverses_id = l.id)";

    public async Task<CommissionStandingRow?> GetStandingAsync(Guid providerId, DateOnly today, bool forUpdate, CancellationToken ct)
    {
        // Payments and credits pay the oldest commission first, so what is unpaid is the newest commission adding up to
        // the balance; the oldest of those sets the next due date.
        var rows = await QueryAsync<StandingRow>($$"""
            SELECT p.id AS ProviderId, p.user_id AS UserId, p.account_type AS AccountType, p.commission_balance_paise AS BalancePaise,
                   p.commission_blocked_at AS BlockedAt, p.commission_warned_due_on AS WarnedDueOn,
                   COALESCE((SELECT sum(l.amount_paise) FROM provider_ledger l
                             WHERE l.provider_id = p.id AND l.kind = 'commission' AND l.due_on >= @Today::date AND {{NotReversed}}), 0) AS NotYetDuePaise,
                   o.due_on AS OldestDueOn,
                   p.commission_balance_paise - COALESCE((SELECT sum(l.amount_paise) FROM provider_ledger l
                             WHERE l.provider_id = p.id AND l.kind = 'commission' AND l.due_on > o.due_on AND {{NotReversed}}), 0) AS DueByOldestPaise
            FROM providers p
            LEFT JOIN LATERAL (
              SELECT c.due_on FROM (
                SELECT due_on, sum(amount_paise) OVER (ORDER BY created_at DESC, id DESC) AS cum
                FROM provider_ledger l WHERE l.provider_id = p.id AND l.kind = 'commission' AND {{NotReversed}}) c
              WHERE p.commission_balance_paise > 0 AND c.cum >= p.commission_balance_paise
              ORDER BY c.cum LIMIT 1) o ON true
            WHERE p.id = @ProviderId
            {{(forUpdate ? "FOR UPDATE OF p" : "")}}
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
                   COALESCE(u.display_name, u.phone_e164) AS RecordedByName, l.created_at AS CreatedAt,
                   EXISTS (SELECT 1 FROM provider_ledger r WHERE r.reverses_id = l.id) AS Reversed, count(*) OVER () AS Total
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
                   c.booking_id IS NOT NULL AS Charged,
                   EXISTS (SELECT 1 FROM provider_ledger x JOIN provider_ledger rv ON rv.reverses_id = x.id
                           WHERE x.booking_id = @Id AND x.kind = 'commission') AS Reversed
            FROM (SELECT 1) one
            LEFT JOIN booking_commissions c ON c.booking_id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        var r = rows[0];
        if (!r.Charged && r.OfferCreditPaise == 0 && r.ReferralCreditPaise == 0) return null;
        return new BookingPlatformFee(r.BasePaise ?? 0, r.RateBps ?? 0, r.AmountPaise ?? 0, r.DueOn is { } d ? DateOnly.FromDateTime(d) : null,
            r.OfferCreditPaise, r.ReferralCreditPaise, r.Reversed);
    }

    public async Task<Guid> AddEntryAsync(LedgerEntryInput entry, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var id = (await QueryAsync<Guid>("""
            INSERT INTO provider_ledger (provider_id, kind, amount_paise, method, reference, paid_on, reason, reverses_id, recorded_by, created_at)
            VALUES (@ProviderId, @Kind, @AmountPaise, @Method, @Reference, @PaidOn::date, @Reason, @ReversesId, @RecordedBy, @Now)
            RETURNING id
            """, new
        {
            entry.ProviderId,
            entry.Kind,
            entry.AmountPaise,
            entry.Method,
            entry.Reference,
            PaidOn = entry.PaidOn?.ToDateTime(TimeOnly.MinValue),
            entry.Reason,
            entry.ReversesId,
            entry.RecordedBy,
            entry.Now,
        }, ct).ConfigureAwait(false))[0];
        await ExecuteAsync("UPDATE providers SET commission_balance_paise = commission_balance_paise + @AmountPaise WHERE id = @ProviderId",
            new { entry.ProviderId, entry.AmountPaise }, ct).ConfigureAwait(false);
        return id;
    }

    public async Task<(string Kind, long AmountPaise, bool Reversed)?> GetEntryAsync(Guid providerId, Guid entryId, CancellationToken ct)
    {
        var rows = await QueryAsync<(string Kind, long AmountPaise, bool Reversed)>("""
            SELECT l.kind, l.amount_paise, EXISTS (SELECT 1 FROM provider_ledger r WHERE r.reverses_id = l.id)
            FROM provider_ledger l WHERE l.id = @EntryId AND l.provider_id = @ProviderId
            """, new { ProviderId = providerId, EntryId = entryId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    // Overdue: the balance not covered by commission that is not yet due (payments pay the oldest first).
    private const string BalancesSql = """
        SELECT p.id AS ProviderId, u.display_name AS Name, p.business_name AS BusinessName, u.phone_e164 AS Phone,
               p.account_type AS AccountType, p.commission_balance_paise AS BalancePaise, p.commission_blocked_at AS BlockedAt,
               COALESCE(p.business_name, u.display_name, u.phone_e164) AS SortName,
               GREATEST(0, p.commission_balance_paise - COALESCE((SELECT sum(l.amount_paise) FROM provider_ledger l
                    WHERE l.provider_id = p.id AND l.kind = 'commission' AND l.due_on >= @Today::date
                      AND NOT EXISTS (SELECT 1 FROM provider_ledger rv WHERE rv.reverses_id = l.id)), 0))::bigint AS OverduePaise
        FROM providers p
        JOIN users u ON u.id = p.user_id
        WHERE p.commission_balance_paise <> 0 OR p.commission_blocked_at IS NOT NULL
        """;

    private static readonly Dictionary<string, string> BalanceColumns = new()
    {
        ["balance"] = "b.BalancePaise",
        ["overdue"] = "b.OverduePaise",
        ["name"] = "b.SortName",
        ["blockedAt"] = "b.BlockedAt",
    };

    public async Task<PagedResult<CommissionBalanceItem>> ListBalancesAsync(string? filter, DateOnly today, ListQuery list, PageRequest page,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<BalanceRow>($$"""
            WITH b AS ({{BalancesSql}})
            SELECT b.*, count(*) OVER () AS Total FROM b
            WHERE (@Filter::text IS NULL
                   OR (@Filter = 'owed' AND b.BalancePaise > 0)
                   OR (@Filter = 'overdue' AND b.OverduePaise > 0)
                   OR (@Filter = 'blocked' AND b.BlockedAt IS NOT NULL)
                   OR (@Filter = 'credit' AND b.BalancePaise < 0))
              AND (@Search::text IS NULL OR b.Name ILIKE @Search OR b.BusinessName ILIKE @Search OR b.Phone LIKE @Digits)
            ORDER BY {{SqlSort.OrderBy(list.Sort, BalanceColumns, "b.OverduePaise DESC, b.BalancePaise DESC, b.ProviderId", "b.ProviderId")}}
            OFFSET @Skip LIMIT @Take
            """, new
        {
            Filter = filter,
            Today = today.ToDateTime(TimeOnly.MinValue),
            Search = SqlSort.Contains(list.Search),
            Digits = SqlSort.Digits(list.Search),
            page.Skip,
            Take = page.PageSize,
        }, ct).ConfigureAwait(false);
        var items = rows.Select(r => new CommissionBalanceItem(r.ProviderId, r.Name, r.BusinessName, r.Phone, r.AccountType, r.BalancePaise,
            r.OverduePaise, DbTime.ToOffset(r.BlockedAt))).ToList();
        return new PagedResult<CommissionBalanceItem>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<CommissionTotals> GetTotalsAsync(DateOnly today, CancellationToken ct) =>
        (await QueryAsync<CommissionTotals>($$"""
            WITH b AS ({{BalancesSql}})
            SELECT COALESCE(sum(b.BalancePaise) FILTER (WHERE b.BalancePaise > 0), 0)::bigint AS OwedPaise,
                   COALESCE(-sum(b.BalancePaise) FILTER (WHERE b.BalancePaise < 0), 0)::bigint AS CreditPaise,
                   COALESCE(sum(b.OverduePaise), 0)::bigint AS OverduePaise,
                   count(*) FILTER (WHERE b.BlockedAt IS NOT NULL)::int AS BlockedCount
            FROM b
            """, new { Today = today.ToDateTime(TimeOnly.MinValue) }, ct).ConfigureAwait(false))[0];

    public async Task<IReadOnlyList<CommissionMonth>> GetMonthsAsync(DateTimeOffset from, CancellationToken ct) =>
        await QueryAsync<CommissionMonth>("""
            WITH l AS (
              SELECT to_char(created_at AT TIME ZONE 'Asia/Kolkata', 'YYYY-MM') AS month, kind, amount_paise
              FROM provider_ledger e WHERE created_at >= @From
                AND NOT EXISTS (SELECT 1 FROM provider_ledger rv WHERE rv.reverses_id = e.id)),
            w AS (
              SELECT to_char(created_at AT TIME ZONE 'Asia/Kolkata', 'YYYY-MM') AS month, count(*)::int AS bookings, sum(base_paise)::bigint AS work
              FROM booking_commissions bc WHERE created_at >= @From
                AND NOT EXISTS (SELECT 1 FROM provider_ledger c JOIN provider_ledger rv ON rv.reverses_id = c.id
                                WHERE c.booking_id = bc.booking_id AND c.kind = 'commission')
              GROUP BY 1),
            months AS (SELECT month FROM l UNION SELECT month FROM w)
            SELECT m.month AS Month, COALESCE(w.bookings, 0) AS Bookings, COALESCE(w.work, 0) AS WorkPaise,
                   COALESCE((SELECT sum(amount_paise) FROM l WHERE l.month = m.month AND kind = 'commission'), 0)::bigint AS CommissionPaise,
                   COALESCE((SELECT -sum(amount_paise) FROM l WHERE l.month = m.month AND kind IN ('offer_credit', 'referral_credit')), 0)::bigint AS CreditsPaise,
                   COALESCE((SELECT -sum(amount_paise) FROM l WHERE l.month = m.month AND kind = 'payment'), 0)::bigint AS CollectedPaise,
                   COALESCE((SELECT sum(amount_paise) FROM l WHERE l.month = m.month AND kind = 'payout'), 0)::bigint AS PaidOutPaise,
                   COALESCE((SELECT -sum(amount_paise) FROM l WHERE l.month = m.month AND kind = 'waiver'), 0)::bigint AS WaivedPaise
            FROM months m LEFT JOIN w ON w.month = m.month
            ORDER BY m.month DESC
            """, new { From = from }, ct).ConfigureAwait(false);

    public async Task<(string? Name, string? BusinessName, string Phone)?> GetProviderNameAsync(Guid providerId, CancellationToken ct)
    {
        var rows = await QueryAsync<(string? Name, string? BusinessName, string Phone)>("""
            SELECT u.display_name, p.business_name, u.phone_e164 FROM providers p JOIN users u ON u.id = p.user_id WHERE p.id = @Id
            """, new { Id = providerId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    private sealed class BalanceRow
    {
        public Guid ProviderId { get; set; }
        public string? Name { get; set; }
        public string? BusinessName { get; set; }
        public string Phone { get; set; } = "";
        public string AccountType { get; set; } = "";
        public long BalancePaise { get; set; }
        public long OverduePaise { get; set; }
        public DateTime? BlockedAt { get; set; }
        public string? SortName { get; set; }
        public long Total { get; set; }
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
        public bool Reversed { get; set; }
        public long Total { get; set; }

        public LedgerEntry ToModel() =>
            new(Id, Kind, AmountPaise, BookingId, BookingCode, DueOn is { } d ? DateOnly.FromDateTime(d) : null, Method, Reference,
                PaidOn is { } p ? DateOnly.FromDateTime(p) : null, Reason, RecordedByName, DbTime.ToOffset(CreatedAt), Reversed);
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
        public bool Reversed { get; set; }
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
