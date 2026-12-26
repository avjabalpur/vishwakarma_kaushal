namespace VishwakarmaKaushal.Application.Commission;

/// <summary>
/// What completing a booking charges and credits: the commission (with the rule applied, kept on the booking) and the
/// platform-funded discounts credited to the professional.
/// </summary>
public sealed record CommissionCharge(
    Guid BookingId,
    Guid ProviderId,
    string AccountType,
    long BasePaise,
    int RateBps,
    long MinPaise,
    long MaxPaise,
    long AmountPaise,
    DateOnly DueOn,
    long OfferCreditPaise,
    long ReferralCreditPaise,
    DateTimeOffset Now);

/// <summary>A professional's ledger with the platform and their running balance (docs/architecture/commission.md).</summary>
public interface ICommissionRepository
{
    /// <summary>Writes the booking's commission and credits and updates the balance, in the caller's transaction.</summary>
    Task ChargeAsync(CommissionCharge charge, CancellationToken ct);
}
