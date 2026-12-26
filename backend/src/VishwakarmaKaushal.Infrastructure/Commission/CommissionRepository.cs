using Dapper;
using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Domain.Providers;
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
