using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Application.Referrals;

public sealed class ReferralQueries(IReferralRepository referrals)
{
    /// <summary>The user's code (made on first use), counts, and the rewards they can earn now.</summary>
    public async Task<MyReferral> GetMineAsync(Guid userId, CancellationToken ct)
    {
        var code = await GetOrCreateCodeAsync(userId, ct).ConfigureAwait(false);
        var party = await referrals.GetPartyAsync(userId, ct).ConfigureAwait(false);
        var stats = await referrals.GetStatsAsync(userId, ct).ConfigureAwait(false);
        var offers = (await referrals.GetRulesAsync(ct).ConfigureAwait(false))
            .Where(r => r.IsActive && r.ReferrerType == party)
            .Select(r => new ReferralOffer(r.ReferredType, r.ReferrerReward, r.ReferrerAmountPaise, r.ReferredReward, r.ReferredAmountPaise))
            .ToList();
        return new MyReferral(code, party, stats.Invited, stats.Qualified, stats.CreditPaise, stats.CreditAvailablePaise, stats.CashPaise, offers);
    }

    public Task<IReadOnlyList<ReferralRule>> GetRulesAsync(CancellationToken ct) => referrals.GetRulesAsync(ct);

    public Task<PagedResult<AdminReferral>> GetReferralsAsync(string? status, string? search, PageRequest page, CancellationToken ct) =>
        referrals.GetReferralsAsync(string.IsNullOrWhiteSpace(status) ? null : status, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), page, ct);

    public Task<ReferralSummary> GetSummaryAsync(CancellationToken ct) => referrals.GetSummaryAsync(ct);

    private async Task<string> GetOrCreateCodeAsync(Guid userId, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var existing = await referrals.GetCodeAsync(userId, ct).ConfigureAwait(false);
            if (existing is not null) return existing;
            await referrals.TryCreateCodeAsync(userId, ShortCodes.New(), ct).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Could not create a referral code after 10 attempts.");
    }
}
