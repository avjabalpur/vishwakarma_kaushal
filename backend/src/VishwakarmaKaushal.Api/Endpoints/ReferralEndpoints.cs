using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Referrals;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Amounts in paise. Rewards: customer side none | booking_credit; provider side none | cash, and fee_waiver for the new professional.</summary>
public sealed record ReferralRuleRequest(
    bool? IsActive,
    string? ReferrerReward,
    long? ReferrerAmountPaise,
    string? ReferredReward,
    long? ReferredAmountPaise,
    int? MonthlyCap = null);

public sealed record CancelReferralRequest(string? Reason);

/// <summary>Action: paid (cash rewards only; note: how it was paid) or cancelled (note: why, required).</summary>
public sealed record SettleRewardRequest(string? Action, string? Note);

/// <summary>Referral codes: a user's own code, and the admin screens for reward rules, referrals and rewards.</summary>
internal static class ReferralEndpoints
{
    public static RouteGroupBuilder MapReferralEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me/referral", (ICurrentUser user, ReferralQueries q, CancellationToken ct) => q.GetMineAsync(user.RequireUserId(), ct))
            .WithTags("Users")
            .RequireAuthorization()
            .WithSummary("The signed-in user's referral code (made on first use), people who joined with it, rewards earned, "
                + "and the rewards on offer now.");

        var admin = api.MapGroup("/admin").WithTags("Admin: referrals");

        admin.MapGet("/referral-rules", (ReferralQueries q, CancellationToken ct) => q.GetRulesAsync(ct))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("The four reward rules: customer or professional inviting a customer or professional.");

        admin.MapPut("/referral-rules/{referrerType}/{referredType}", async Task<Results<NoContent, ProblemHttpResult>> (
                string referrerType, string referredType, ReferralRuleRequest b, ReferralCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateRuleAsync(referrerType, referredType,
                    new ReferralRuleInput(b.IsActive, b.ReferrerReward, b.ReferrerAmountPaise, b.ReferredReward, b.ReferredAmountPaise, b.MonthlyCap), ct), http))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Changes one rule. Applies to referrals that qualify from now on.");

        admin.MapGet("/referrals", (string? status, string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging,
                ReferralQueries q, CancellationToken ct) =>
                q.GetReferralsAsync(status, ListSorts.Referrals.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Referrals, newest first, with their rewards. status: pending | qualified | cancelled | to_pay (cash still to pay). "
                + "search: either person's name or phone; sort: createdAt or qualifiedAt; dir: asc or desc.");

        admin.MapGet("/referrals/summary", (ReferralQueries q, CancellationToken ct) => q.GetSummaryAsync(ct))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Pending and qualified referrals, cash rewards still to pay, and booking credit not yet used.");

        admin.MapPost("/referrals/{id:guid}/cancel", async Task<Results<NoContent, ProblemHttpResult>> (
                Guid id, CancelReferralRequest b, ReferralCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.CancelReferralAsync(id, b.Reason, ct), http))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Cancels a pending referral (for example a fake account), so it never earns rewards.");

        admin.MapPost("/referral-rewards/{id:guid}/settle", async Task<Results<NoContent, ProblemHttpResult>> (
                Guid id, SettleRewardRequest b, ReferralCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SettleRewardAsync(id, b.Action, b.Note, ct), http))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Marks a cash reward as paid by hand, or cancels an earned reward.");

        return api;
    }
}
