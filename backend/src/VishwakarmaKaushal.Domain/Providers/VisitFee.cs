namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>
/// A professional's visit charge: it pays for the trip, so it is set once for the professional, not per service, and
/// applies to every booking. The professional may set a work amount above which the visit is not charged when the
/// customer books the work in the same visit. No visit charge means free visits.
/// </summary>
public static class VisitFee
{
    /// <summary>The highest visit charge, in paise (₹1,00,000).</summary>
    public const long MaxPaise = 10_000_000;

    /// <summary>The database CHECK constraints (amounts above ₹0, a waiver only with a visit charge) plus the highest amounts.</summary>
    public static bool IsValid(long? visitFeePaise, long? waivedAbovePaise) =>
        visitFeePaise is null or (> 0 and <= MaxPaise)
        && (waivedAbovePaise is null || (visitFeePaise is not null && waivedAbovePaise is > 0 and <= PricingTypes.MaxPricePaise));

    /// <summary>
    /// What the customer pays for the visit, in paise: nothing when the work is booked in the same visit and costs
    /// more than the professional's amount, otherwise the visit charge.
    /// </summary>
    public static long ChargePaise(long visitFeePaise, long? waivedAbovePaise, bool workBookedInSameVisit, long workAmountPaise) =>
        workBookedInSameVisit && waivedAbovePaise is not null && workAmountPaise > waivedAbovePaise ? 0 : visitFeePaise;
}
