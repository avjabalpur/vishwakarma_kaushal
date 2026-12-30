using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Common;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Money received from or paid to a professional. Amount in paise; method cash | upi | bank_transfer | other; paidOn yyyy-MM-dd (default today).</summary>
public sealed record LedgerMoneyRequest(long AmountPaise, string? Method, string? Reference, DateOnly? PaidOn, string? Note);

/// <summary>kind: waiver (amount forgiven, positive), adjustment (positive adds to what is owed, negative removes) or reversal (reversesId; amount ignored).</summary>
public sealed record LedgerCorrectionRequest(string? Kind, long AmountPaise, string? Reason, Guid? ReversesId);

/// <summary>The platform's commission (docs/architecture/commission.md): the professional's balance and ledger, and the admin side.</summary>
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

        var admin = api.MapGroup("/admin").WithTags("Admin");

        admin.MapGet("/commission", (string? filter, string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging,
                CommissionManagement m, CancellationToken ct) =>
                m.ListBalancesAsync(filter, ListSorts.CommissionBalances.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .RequirePermission(Permissions.CommissionView)
            .WithSummary("Professionals with a platform fee balance or a block, most overdue first. filter: owed | overdue | blocked | credit "
                + "(the platform owes them); search: name, business name or phone; sort: balance, overdue, name or blockedAt, dir: asc or desc.");

        admin.MapGet("/commission/totals", (CommissionManagement m, CancellationToken ct) => m.GetTotalsAsync(ct))
            .RequirePermission(Permissions.CommissionView)
            .WithSummary("Owed by professionals, owed to professionals, overdue, and how many are blocked.");

        admin.MapGet("/commission/months", (int? months, CommissionManagement m, CancellationToken ct) => m.GetMonthsAsync(months, ct))
            .RequirePermission(Permissions.CommissionView)
            .WithSummary("The last months (default 6, up to 24; India time), newest first: bookings charged, work value, commission, credits, "
                + "collected, paid out and waived.");

        admin.MapGet("/providers/{id:guid}/commission", async Task<Results<Ok<AdminProviderCommission>, ProblemHttpResult>> (Guid id,
                CommissionManagement m, HttpContext http, CancellationToken ct) => Respond(await m.GetAsync(id, ct).ConfigureAwait(false), http))
            .RequirePermission(Permissions.CommissionView)
            .WithSummary("One professional's balance, overdue amount, next due amount and date, block and rule.");

        admin.MapGet("/providers/{id:guid}/commission/entries", async Task<Results<Ok<PagedResult<LedgerEntry>>, ProblemHttpResult>> (Guid id,
                string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging, CommissionManagement m,
                HttpContext http, CancellationToken ct) =>
                Respond(await m.ListEntriesAsync(id, ListSorts.Ledger.Query(search, sort, dir), paging.Request(page, pageSize), ct)
                    .ConfigureAwait(false), http))
            .RequirePermission(Permissions.CommissionView)
            .WithSummary("One professional's ledger with who recorded each entry. search: booking code, reason or reference; sort: createdAt or amount.");

        admin.MapPost("/providers/{id:guid}/commission/payments", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                LedgerMoneyRequest b, CommissionManagement m, HttpContext http, CancellationToken ct) =>
                NoContentOr(await m.RecordPaymentAsync(id, new LedgerMoneyInput(b.AmountPaise, b.Method, b.Reference, b.PaidOn, b.Note), ct)
                    .ConfigureAwait(false), http))
            .RequirePermission(Permissions.CommissionManage)
            .WithSummary("Records money the professional paid the platform. Unblocks them at once when nothing is overdue any more.");

        admin.MapPost("/providers/{id:guid}/commission/payouts", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                LedgerMoneyRequest b, CommissionManagement m, HttpContext http, CancellationToken ct) =>
                NoContentOr(await m.RecordPayoutAsync(id, new LedgerMoneyInput(b.AmountPaise, b.Method, b.Reference, b.PaidOn, b.Note), ct)
                    .ConfigureAwait(false), http))
            .RequirePermission(Permissions.CommissionManage)
            .WithSummary("Records money the platform paid the professional: at most what it owes them (e.g. offer credits).");

        admin.MapPost("/providers/{id:guid}/commission/corrections", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                LedgerCorrectionRequest b, CommissionManagement m, HttpContext http, CancellationToken ct) =>
                NoContentOr(await m.CorrectAsync(id, new LedgerCorrectionInput(b.Kind, b.AmountPaise, b.Reason, b.ReversesId), ct)
                    .ConfigureAwait(false), http))
            .RequirePermission(Permissions.CommissionManage)
            .WithSummary("A waiver, adjustment or reversal with a reason (5–500 characters). Audited; the professional is told.");

        return api;
    }
}
