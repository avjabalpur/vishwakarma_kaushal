using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>
/// A professional's visit charge. Each professional sets their own: no charge, or an amount; and optionally a work
/// amount above which the visit is free when the customer books the work in the same visit.
/// </summary>
public static class VisitFee
{
    public static readonly Error Invalid = Error.Validation(
        "provider.invalid_visit_fee",
        "Enter a visit charge above ₹0. To make the visit free for bigger jobs, also enter a work amount above ₹0.");

    /// <summary>Same rules as the database CHECK constraints, so the user gets a clear message first.</summary>
    public static Result Validate(long? feePaise, long? waivedAbovePaise) =>
        feePaise is <= 0 || waivedAbovePaise is <= 0 || (waivedAbovePaise is not null && feePaise is null)
            ? Invalid
            : Result.Success();

    /// <summary>
    /// What the customer pays for the visit, in paise. Nothing when there is no visit charge, or when the work is booked
    /// in the same visit and costs more than the professional's limit. For the booking flow.
    /// </summary>
    public static long ChargePaise(long? feePaise, long? waivedAbovePaise, bool workBookedInSameVisit, long workAmountPaise)
    {
        if (feePaise is null) return 0;
        var waived = workBookedInSameVisit && waivedAbovePaise is not null && workAmountPaise > waivedAbovePaise;
        return waived ? 0 : feePaise.Value;
    }
}
