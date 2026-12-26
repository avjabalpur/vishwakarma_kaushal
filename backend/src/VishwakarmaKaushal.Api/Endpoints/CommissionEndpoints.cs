using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Common;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>The platform's commission (docs/architecture/commission.md): the professional's balance and ledger.</summary>
internal static class CommissionEndpoints
{
    public static RouteGroupBuilder MapCommissionEndpoints(this RouteGroupBuilder api)
    {
        var mine = api.MapGroup("/me/provider/commission").WithTags("Commission").RequirePermission(Permissions.ProviderProfileManage);

        mine.MapGet("", async Task<Results<Ok<ProviderCommissionSummary>, ProblemHttpResult>> (ProviderCommission c, HttpContext http,
                CancellationToken ct) => Respond(await c.GetSummaryAsync(ct).ConfigureAwait(false), http))
            .WithSummary("Your platform fee: balance (negative: the platform owes you), overdue amount, the next amount and its due "
                + "date, whether new bookings are blocked, the rule in force and how to pay.");

        mine.MapGet("/entries", async Task<Results<Ok<PagedResult<LedgerEntry>>, ProblemHttpResult>> (string? search, string? sort,
                string? dir, int? page, int? pageSize, PaginationPolicy paging, ProviderCommission c, HttpContext http, CancellationToken ct) =>
                Respond(await c.ListEntriesAsync(ListSorts.Ledger.Query(search, sort, dir), paging.Request(page, pageSize), ct)
                    .ConfigureAwait(false), http))
            .WithSummary("Your ledger with the platform, newest first: commission, offer and referral credits, payments, payouts and "
                + "corrections. search: booking code, reason or reference; sort: createdAt or amount, dir: asc or desc.");

        return api;
    }
}
