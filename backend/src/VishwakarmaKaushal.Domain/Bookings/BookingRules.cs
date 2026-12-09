using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Domain.Bookings;

/// <summary>Booking statuses, in the order they happen. Declined and cancelled end a booking early.</summary>
public static class BookingStatus
{
    public const string Requested = "requested";
    public const string Confirmed = "confirmed";
    public const string InProgress = "in_progress";
    public const string Completed = "completed";
    public const string Declined = "declined";
    public const string Cancelled = "cancelled";

    public static readonly IReadOnlySet<string> Active = new HashSet<string> { Requested, Confirmed, InProgress };

    /// <summary>Phone numbers and the exact address are shared only once the professional has accepted.</summary>
    public static bool SharesContacts(string status) => status is Confirmed or InProgress or Completed;

    /// <summary>The professional can send or revise a quotation once they have accepted and until the work is finished.</summary>
    public static bool AllowsQuotation(string status) => status is Confirmed or InProgress;

    /// <summary>The customer can cancel until the work has started; the professional only after accepting.</summary>
    public static bool CustomerCanCancel(string status) => status is Requested or Confirmed;

    public static bool ProviderCanCancel(string status) => status is Confirmed;
}

public static class TimeSlots
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "morning", "afternoon", "evening", "flexible" };
}

/// <summary>The kinds of photos on a booking: the customer's when booking, the professional's before and after.</summary>
public static class BookingPhotoKinds
{
    public const string Request = "request";
    public const string Before = "before";
    public const string After = "after";

    /// <summary>Most photos of one kind on one booking.</summary>
    public const int MaxPerKind = 5;
}

/// <summary>What the customer pays when the work is finished, in paise.</summary>
public sealed record BookingCharges(long WorkPaise, long VisitChargePaise, long TotalPaise);

public static class BookingPricing
{
    /// <summary>
    /// The amount agreed when booking, before any quotation: the listed price for fixed-price services, otherwise none
    /// (the professional sends a quotation).
    /// </summary>
    public static long? InitialAgreedAmount(string pricingType, long? priceMinPaise) =>
        pricingType == PricingTypes.Fixed ? priceMinPaise : null;

    /// <summary>
    /// The charges at completion, or null when the work price is still not agreed. Per-visit services may finish with
    /// the visit only (the customer declined the quotation or no further work was needed); the visit charge is waived
    /// when the accepted work costs more than the professional's amount.
    /// </summary>
    public static BookingCharges? Settle(string pricingType, long? visitFeePaise, long? waivedAbovePaise, long? agreedAmountPaise)
    {
        if (pricingType == PricingTypes.PerVisit)
        {
            var work = agreedAmountPaise ?? 0;
            var visit = VisitFee.ChargePaise(visitFeePaise ?? 0, waivedAbovePaise, agreedAmountPaise is not null, work);
            return new BookingCharges(work, visit, work + visit);
        }

        return agreedAmountPaise is { } agreed ? new BookingCharges(agreed, 0, agreed) : null;
    }
}
