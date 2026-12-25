using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Referrals;

public sealed class ReferralRepository(DbSession session) : IReferralRepository
{
    private const string RuleSelect = """
        SELECT r.referrer_type AS ReferrerType, r.referred_type AS ReferredType, r.is_active AS IsActive,
               r.referrer_reward AS ReferrerReward, r.referrer_amount_paise AS ReferrerAmountPaise,
               r.referred_reward AS ReferredReward, r.referred_amount_paise AS ReferredAmountPaise,
               r.monthly_cap AS MonthlyCap, r.updated_at AS UpdatedAt, COALESCE(u.display_name, u.phone_e164) AS UpdatedByName
        FROM referral_rules r
        LEFT JOIN users u ON u.id = r.updated_by
        """;

    public async Task<string?> GetCodeAsync(Guid userId, CancellationToken ct) =>
        (await QueryAsync<string>("SELECT code FROM referral_codes WHERE user_id = @UserId", new { UserId = userId }, ct).ConfigureAwait(false))
        .FirstOrDefault();

    public async Task<bool> TryCreateCodeAsync(Guid userId, string code, CancellationToken ct) =>
        await ExecuteAsync("INSERT INTO referral_codes (user_id, code) VALUES (@UserId, @Code) ON CONFLICT DO NOTHING",
            new { UserId = userId, Code = code }, ct).ConfigureAwait(false) == 1;

    public async Task<Guid?> FindActiveReferrerAsync(string code, CancellationToken ct) =>
        (await QueryAsync<Guid>("""
            SELECT c.user_id FROM referral_codes c JOIN users u ON u.id = c.user_id
            WHERE c.code = @Code AND u.status = 'active'
            """, new { Code = code }, ct).ConfigureAwait(false)).Select(id => (Guid?)id).FirstOrDefault();

    public Task CreateReferralAsync(Guid referrerId, Guid referredId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO referrals (referrer_id, referred_id, created_at) VALUES (@ReferrerId, @ReferredId, @Now)
            ON CONFLICT (referred_id) DO NOTHING
            """, new { ReferrerId = referrerId, ReferredId = referredId, Now = now.ToUniversalTime() }, ct);

    public async Task<string> GetPartyAsync(Guid userId, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM providers WHERE user_id = @UserId AND status = 'approved')",
            new { UserId = userId }, ct).ConfigureAwait(false))[0]
            ? ReferralParties.Provider
            : ReferralParties.Customer;

    public async Task<(Guid Id, Guid ReferrerId)?> GetPendingReferralOfAsync(Guid referredId, CancellationToken ct)
    {
        var rows = await QueryAsync<PendingRow>("""
            SELECT id AS Id, referrer_id AS ReferrerId FROM referrals WHERE referred_id = @ReferredId AND status = 'pending'
            """, new { ReferredId = referredId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].Id, rows[0].ReferrerId);
    }

    public Task MarkQualifiedAsync(Guid referralId, string referrerType, string referredType, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE referrals SET status = 'qualified', referrer_type = @ReferrerType, referred_type = @ReferredType, qualified_at = @Now
            WHERE id = @Id AND status = 'pending'
            """, new { Id = referralId, ReferrerType = referrerType, ReferredType = referredType, Now = now.ToUniversalTime() }, ct);

    public async Task<int> CountReferrerRewardsThisMonthAsync(
        Guid referrerId, string referrerType, string referredType, DateTimeOffset now, CancellationToken ct) =>
        (await QueryAsync<int>("""
            SELECT count(*)::int FROM referral_rewards w JOIN referrals r ON r.id = w.referral_id
            WHERE w.user_id = @ReferrerId AND w.side = 'referrer' AND w.status <> 'cancelled'
              AND r.referrer_type = @ReferrerType AND r.referred_type = @ReferredType
              AND date_trunc('month', w.created_at AT TIME ZONE 'Asia/Kolkata')
                = date_trunc('month', CAST(@Now AS timestamptz) AT TIME ZONE 'Asia/Kolkata')
            """, new { ReferrerId = referrerId, ReferrerType = referrerType, ReferredType = referredType, Now = now.ToUniversalTime() }, ct)
            .ConfigureAwait(false))[0];

    public Task AddRewardAsync(Guid referralId, Guid userId, string side, string kind, long amountPaise, string status, string? note, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO referral_rewards (referral_id, user_id, side, kind, amount_paise, status, note)
            VALUES (@ReferralId, @UserId, @Side, @Kind, @AmountPaise, @Status, @Note)
            ON CONFLICT (referral_id, side) DO NOTHING
            """, new { ReferralId = referralId, UserId = userId, Side = side, Kind = kind, AmountPaise = amountPaise, Status = status, Note = note }, ct);

    public Task WaiveJoiningFeeAsync(Guid userId, Guid adminId, string note, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO provider_joining_fees (provider_id, status, note, recorded_by, recorded_at)
            SELECT p.id, 'waived', @Note, @AdminId, @Now FROM providers p WHERE p.user_id = @UserId
            ON CONFLICT (provider_id) DO NOTHING
            """, new { UserId = userId, AdminId = adminId, Note = note, Now = now.ToUniversalTime() }, ct);

    public async Task<ReferralRule?> GetRuleAsync(string referrerType, string referredType, CancellationToken ct) =>
        (await QueryAsync<RuleRow>(RuleSelect + " WHERE r.referrer_type = @ReferrerType AND r.referred_type = @ReferredType",
            new { ReferrerType = referrerType, ReferredType = referredType }, ct).ConfigureAwait(false))
        .Select(r => r.ToModel()).FirstOrDefault();

    public async Task<IReadOnlyList<ReferralRule>> GetRulesAsync(CancellationToken ct) =>
        (await QueryAsync<RuleRow>(RuleSelect + " ORDER BY r.referrer_type, r.referred_type", new { }, ct).ConfigureAwait(false))
        .Select(r => r.ToModel()).ToList();

    public Task UpdateRuleAsync(string referrerType, string referredType, ReferralRuleInput input, Guid adminId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ExecuteAsync("""
            UPDATE referral_rules
            SET is_active = @IsActive, referrer_reward = @ReferrerReward, referrer_amount_paise = @ReferrerAmountPaise,
                referred_reward = @ReferredReward, referred_amount_paise = @ReferredAmountPaise, monthly_cap = @MonthlyCap,
                updated_by = @AdminId, updated_at = now()
            WHERE referrer_type = @ReferrerType AND referred_type = @ReferredType
            """, new
        {
            ReferrerType = referrerType,
            ReferredType = referredType,
            IsActive = input.IsActive ?? false,
            input.ReferrerReward,
            ReferrerAmountPaise = input.ReferrerAmountPaise ?? 0,
            input.ReferredReward,
            ReferredAmountPaise = input.ReferredAmountPaise ?? 0,
            input.MonthlyCap,
            AdminId = adminId,
        }, ct);
    }

    public async Task<(int Invited, int Qualified, long CreditPaise, long CreditAvailablePaise, long CashPaise)> GetStatsAsync(Guid userId,
        CancellationToken ct)
    {
        var row = (await QueryAsync<StatsRow>("""
            SELECT (SELECT count(*)::int FROM referrals WHERE referrer_id = @UserId AND status <> 'cancelled') AS Invited,
                   (SELECT count(*)::int FROM referrals WHERE referrer_id = @UserId AND status = 'qualified') AS Qualified,
                   (SELECT COALESCE(sum(amount_paise), 0)::bigint FROM referral_rewards
                    WHERE user_id = @UserId AND kind = 'booking_credit' AND status <> 'cancelled') AS CreditPaise,
                   (SELECT COALESCE(sum(amount_paise - used_paise), 0)::bigint FROM referral_rewards
                    WHERE user_id = @UserId AND kind = 'booking_credit' AND status = 'earned') AS CreditAvailablePaise,
                   (SELECT COALESCE(sum(amount_paise), 0)::bigint FROM referral_rewards
                    WHERE user_id = @UserId AND kind = 'cash' AND status <> 'cancelled') AS CashPaise
            """, new { UserId = userId }, ct).ConfigureAwait(false))[0];
        return (row.Invited, row.Qualified, row.CreditPaise, row.CreditAvailablePaise, row.CashPaise);
    }

    public async Task<IReadOnlyList<(Guid Id, long RemainingPaise)>> LockAvailableCreditAsync(Guid userId, CancellationToken ct) =>
        (await QueryAsync<CreditRow>("""
            SELECT id AS Id, amount_paise - used_paise AS RemainingPaise FROM referral_rewards
            WHERE user_id = @UserId AND kind = 'booking_credit' AND status = 'earned' AND used_paise < amount_paise
            ORDER BY created_at, id
            FOR UPDATE
            """, new { UserId = userId }, ct).ConfigureAwait(false)).Select(r => (r.Id, r.RemainingPaise)).ToList();

    public Task UseCreditAsync(Guid rewardId, Guid bookingId, long amountPaise, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE referral_rewards SET used_paise = used_paise + @Amount,
                   status = CASE WHEN used_paise + @Amount >= amount_paise THEN 'used' ELSE status END
            WHERE id = @RewardId AND status = 'earned';
            INSERT INTO booking_credit_uses (booking_id, reward_id, amount_paise, created_at) VALUES (@BookingId, @RewardId, @Amount, @Now);
            """, new { RewardId = rewardId, BookingId = bookingId, Amount = amountPaise, Now = now.ToUniversalTime() }, ct);

    private static readonly Dictionary<string, string> AdminColumns = new()
    {
        ["createdAt"] = "r.created_at",
        ["qualifiedAt"] = "r.qualified_at",
    };

    public async Task<PagedResult<AdminReferral>> GetReferralsAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<ReferralRow>($$"""
            SELECT r.id AS Id, r.referrer_id AS ReferrerId, COALESCE(a.display_name, '') AS ReferrerName, a.phone_e164 AS ReferrerPhone,
                   r.referred_id AS ReferredId, COALESCE(b.display_name, '') AS ReferredName, b.phone_e164 AS ReferredPhone,
                   r.status AS Status, r.referrer_type AS ReferrerType, r.referred_type AS ReferredType,
                   r.created_at AS CreatedAt, r.qualified_at AS QualifiedAt, r.cancel_reason AS CancelReason,
                   count(*) OVER () AS Total
            FROM referrals r
            JOIN users a ON a.id = r.referrer_id
            JOIN users b ON b.id = r.referred_id
            WHERE (@Status IS NULL OR r.status = @Status
                   OR (@Status = 'to_pay' AND EXISTS (SELECT 1 FROM referral_rewards w
                                                      WHERE w.referral_id = r.id AND w.kind = 'cash' AND w.status = 'earned')))
              AND (@Search::text IS NULL OR a.phone_e164 LIKE @Search OR b.phone_e164 LIKE @Search OR a.phone_e164 LIKE @Digits
                   OR b.phone_e164 LIKE @Digits OR a.display_name ILIKE @Search OR b.display_name ILIKE @Search)
            ORDER BY {{SqlSort.OrderBy(list.Sort, AdminColumns, "r.created_at DESC, r.id", "r.id")}}
            LIMIT @Take OFFSET @Skip
            """, new { Status = status, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), Take = page.PageSize, page.Skip }, ct)
            .ConfigureAwait(false);

        var ids = rows.Select(r => r.Id).ToArray();
        var rewards = ids.Length == 0
            ? []
            : await QueryAsync<RewardRow>("""
                SELECT id AS Id, referral_id AS ReferralId, side AS Side, kind AS Kind, amount_paise AS AmountPaise, status AS Status,
                       settled_at AS SettledAt, note AS Note
                FROM referral_rewards WHERE referral_id = ANY(@Ids) ORDER BY side DESC
                """, new { Ids = ids }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new AdminReferral(r.Id, r.ReferrerId, r.ReferrerName, r.ReferrerPhone, r.ReferredId, r.ReferredName,
            r.ReferredPhone, r.Status, r.ReferrerType, r.ReferredType, DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.QualifiedAt), r.CancelReason,
            rewards.Where(w => w.ReferralId == r.Id)
                .Select(w => new AdminReferralReward(w.Id, w.Side, w.Kind, w.AmountPaise, w.Status, DbTime.ToOffset(w.SettledAt), w.Note))
                .ToList())).ToList();
        return new PagedResult<AdminReferral>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<ReferralSummary> GetSummaryAsync(CancellationToken ct) =>
        (await QueryAsync<ReferralSummary>("""
            SELECT (SELECT count(*) FROM referrals WHERE status = 'pending') AS Pending,
                   (SELECT count(*) FROM referrals WHERE status = 'qualified') AS Qualified,
                   COALESCE((SELECT sum(amount_paise) FROM referral_rewards WHERE kind = 'cash' AND status = 'earned'), 0)::bigint AS CashToPayPaise,
                   (SELECT count(*) FROM referral_rewards WHERE kind = 'cash' AND status = 'earned') AS CashToPayCount,
                   COALESCE((SELECT sum(amount_paise - used_paise) FROM referral_rewards WHERE kind = 'booking_credit' AND status = 'earned'), 0)::bigint
                     AS CreditOutstandingPaise
            """, new { }, ct).ConfigureAwait(false))[0];

    public async Task<(string Status, Guid ReferredId)?> GetReferralStatusAsync(Guid id, CancellationToken ct)
    {
        var rows = await QueryAsync<StatusRow>("SELECT status AS Status, referred_id AS ReferredId FROM referrals WHERE id = @Id",
            new { Id = id }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].Status, rows[0].ReferredId);
    }

    public Task CancelReferralAsync(Guid id, Guid adminId, string reason, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE referrals SET status = 'cancelled', cancelled_at = @Now, cancelled_by = @AdminId, cancel_reason = @Reason
            WHERE id = @Id AND status = 'pending'
            """, new { Id = id, AdminId = adminId, Reason = reason, Now = now.ToUniversalTime() }, ct);

    public async Task<(string Kind, string Status, Guid UserId, long AmountPaise)?> GetRewardAsync(Guid id, CancellationToken ct)
    {
        var rows = await QueryAsync<RewardRow>("""
            SELECT id AS Id, referral_id AS ReferralId, side AS Side, kind AS Kind, amount_paise AS AmountPaise, status AS Status,
                   settled_at AS SettledAt, note AS Note, user_id AS UserId
            FROM referral_rewards WHERE id = @Id
            """, new { Id = id }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].Kind, rows[0].Status, rows[0].UserId, rows[0].AmountPaise);
    }

    public Task SettleRewardAsync(Guid id, string status, Guid adminId, string? note, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE referral_rewards SET status = @Status, settled_at = @Now, settled_by = @AdminId, note = COALESCE(@Note, note)
            WHERE id = @Id AND status = 'earned'
            """, new { Id = id, Status = status, AdminId = adminId, Note = note, Now = now.ToUniversalTime() }, ct);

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

    private sealed class PendingRow
    {
        public Guid Id { get; set; }
        public Guid ReferrerId { get; set; }
    }

    private sealed class StatusRow
    {
        public string Status { get; set; } = "";
        public Guid ReferredId { get; set; }
    }

    private sealed class StatsRow
    {
        public int Invited { get; set; }
        public int Qualified { get; set; }
        public long CreditPaise { get; set; }
        public long CreditAvailablePaise { get; set; }
        public long CashPaise { get; set; }
    }

    private sealed class RuleRow
    {
        public string ReferrerType { get; set; } = "";
        public string ReferredType { get; set; } = "";
        public bool IsActive { get; set; }
        public string ReferrerReward { get; set; } = "";
        public long ReferrerAmountPaise { get; set; }
        public string ReferredReward { get; set; } = "";
        public long ReferredAmountPaise { get; set; }
        public int? MonthlyCap { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? UpdatedByName { get; set; }

        public ReferralRule ToModel() => new(ReferrerType, ReferredType, IsActive, ReferrerReward, ReferrerAmountPaise, ReferredReward,
            ReferredAmountPaise, MonthlyCap, DbTime.ToOffset(UpdatedAt), UpdatedByName);
    }

    private sealed class ReferralRow
    {
        public Guid Id { get; set; }
        public Guid ReferrerId { get; set; }
        public string ReferrerName { get; set; } = "";
        public string ReferrerPhone { get; set; } = "";
        public Guid ReferredId { get; set; }
        public string ReferredName { get; set; } = "";
        public string ReferredPhone { get; set; } = "";
        public string Status { get; set; } = "";
        public string? ReferrerType { get; set; }
        public string? ReferredType { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? QualifiedAt { get; set; }
        public string? CancelReason { get; set; }
        public long Total { get; set; }
    }

    private sealed class RewardRow
    {
        public Guid Id { get; set; }
        public Guid ReferralId { get; set; }
        public Guid UserId { get; set; }
        public string Side { get; set; } = "";
        public string Kind { get; set; } = "";
        public long AmountPaise { get; set; }
        public string Status { get; set; } = "";
        public DateTime? SettledAt { get; set; }
        public string? Note { get; set; }
    }

    private sealed class CreditRow
    {
        public Guid Id { get; set; }
        public long RemainingPaise { get; set; }
    }
}
