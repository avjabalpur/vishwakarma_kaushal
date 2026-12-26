namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>
/// The platform's commission on a completed booking (docs/architecture/commission.md). The rates and limits are admin
/// settings; only the arithmetic lives here.
/// </summary>
public static class CommissionRules
{
    /// <summary>Basis points in 100%.</summary>
    public const int FullRateBps = 10_000;

    /// <summary>
    /// The commission on a work amount: the rate (basis points), rounded to the nearest rupee (half up), raised to the
    /// minimum and cut to the maximum, and never more than the work amount itself. Zero when there is no work amount
    /// (a visit-only booking).
    /// </summary>
    public static long Calculate(long basePaise, int rateBps, long minPaise, long maxPaise)
    {
        if (basePaise <= 0) return 0;
        var rupees = (basePaise * rateBps + FullRateBps * 50L) / (FullRateBps * 100L);
        var amount = Math.Max(rupees * 100, minPaise);
        if (maxPaise > 0) amount = Math.Min(amount, maxPaise);
        return Math.Min(amount, basePaise);
    }

    /// <summary>The work amount: the booking total without the visit charge (zero or less: nothing to charge).</summary>
    public static long WorkAmount(long totalPaise, long visitChargePaise) => Math.Max(0, totalPaise - visitChargePaise);

    /// <summary>
    /// What is overdue when payments and credits pay the oldest amounts first: the balance not covered by
    /// commission that is not yet due. Zero or a negative balance means nothing is overdue.
    /// </summary>
    public static long Overdue(long balancePaise, long notYetDuePaise) => Math.Max(0, balancePaise - notYetDuePaise);
}

/// <summary>Kinds of entries in a professional's ledger with the platform.</summary>
public static class LedgerKinds
{
    public const string Commission = "commission";
    public const string OfferCredit = "offer_credit";
    public const string ReferralCredit = "referral_credit";
    public const string Payment = "payment";
    public const string Payout = "payout";
    public const string Waiver = "waiver";
    public const string Adjustment = "adjustment";
    public const string Reversal = "reversal";
}

/// <summary>How money moved between a professional and the platform.</summary>
public static class LedgerMethods
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "cash", "upi", "bank_transfer", "other" };
}
