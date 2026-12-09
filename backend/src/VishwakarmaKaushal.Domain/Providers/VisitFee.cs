namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>
/// The visit charge of a service priced "per visit". The professional may set a work amount above which the visit is
/// not charged when the customer books the work in the same visit.
/// </summary>
public static class VisitFee
{
    /// <summary>Same rules as the database CHECK constraints: a waiver only on per-visit services, and above ₹0.</summary>
    public static bool IsValidWaiver(string? pricingType, long? waivedAbovePaise) =>
        waivedAbovePaise is null || (pricingType == PricingTypes.PerVisit && waivedAbovePaise > 0);

    /// <summary>
    /// What the customer pays for the visit, in paise: nothing when the work is booked in the same visit and costs
    /// more than the professional's amount, otherwise the visit charge. For the booking flow.
    /// </summary>
    public static long ChargePaise(long visitFeePaise, long? waivedAbovePaise, bool workBookedInSameVisit, long workAmountPaise) =>
        workBookedInSameVisit && waivedAbovePaise is not null && workAmountPaise > waivedAbovePaise ? 0 : visitFeePaise;
}
