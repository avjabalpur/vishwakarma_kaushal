using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Domain.Bookings;

/// <summary>
/// Booking statuses, in the order they happen. Declined, cancelled and expired (not answered in time) end a booking
/// early.
/// </summary>
public static class BookingStatus
{
    public const string Requested = "requested";
    public const string Confirmed = "confirmed";
    public const string InProgress = "in_progress";
    public const string Completed = "completed";
    public const string Declined = "declined";
    public const string Cancelled = "cancelled";
    public const string Expired = "expired";

    public static readonly IReadOnlySet<string> Active = new HashSet<string> { Requested, Confirmed, InProgress };

    /// <summary>Phone numbers and the exact address are shared only once the professional has accepted.</summary>
    public static bool SharesContacts(string status) => status is Confirmed or InProgress or Completed;

    /// <summary>The professional can send or revise a quotation once they have accepted and until the work is finished.</summary>
    public static bool AllowsQuotation(string status) => status is Confirmed or InProgress;

    /// <summary>The customer can cancel until the work has started; the professional only after accepting.</summary>
    public static bool CustomerCanCancel(string status) => status is Requested or Confirmed;

    public static bool ProviderCanCancel(string status) => status is Confirmed;

    /// <summary>The professional can suggest another time instead of accepting, or to move an accepted booking.</summary>
    public static bool AllowsTimeProposal(string status) => status is Requested or Confirmed;
}

/// <summary>
/// The six 2-hour slots of a working day (Indian time), in order. The customer ticks every slot that suits them; the
/// professional confirms one.
/// </summary>
public static class TimeSlots
{
    public static readonly IReadOnlyList<string> Ordered = ["08-10", "10-12", "12-14", "14-16", "16-18", "18-20"];

    public static readonly IReadOnlySet<string> All = new HashSet<string>(Ordered);

    public const int Hours = 2;

    /// <summary>The hour the slot starts (24-hour clock); the slot must be valid.</summary>
    public static int StartHour(string slot) =>
        All.Contains(slot) ? int.Parse(slot.AsSpan(0, 2), System.Globalization.CultureInfo.InvariantCulture)
            : throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown time slot.");

    /// <summary>Distinct valid slots in day order, or null when the list is empty or has an unknown slot.</summary>
    public static IReadOnlyList<string>? Normalize(IEnumerable<string?>? slots)
    {
        if (slots is null) return null;
        var chosen = new HashSet<string>();
        foreach (var slot in slots)
        {
            if (slot is null || !All.Contains(slot)) return null;
            chosen.Add(slot);
        }

        return chosen.Count == 0 ? null : Ordered.Where(chosen.Contains).ToList();
    }
}

/// <summary>How many confirmed jobs a professional takes in one slot (they set it; default 1).</summary>
public static class SlotCapacity
{
    public const int Default = 1;
    public const int Max = 10;
}

/// <summary>The kinds of photos on a booking: the customer's when booking, the professional's before and after.</summary>
public static class BookingPhotoKinds
{
    public const string Request = "request";
    public const string Before = "before";
    public const string After = "after";

    /// <summary>Photos on a work update (see <see cref="BookingProgress"/>).</summary>
    public const string Progress = "progress";

    /// <summary>Most photos of one kind on one booking (request, before, after).</summary>
    public const int MaxPerKind = 5;
}

/// <summary>Jobs that take more than one day: work updates, finish date and part payments.</summary>
public static class BookingProgress
{
    public const int MaxPhotosPerUpdate = 3;
    public const int MaxUpdates = 60;
    public const int MaxPayments = 30;

    /// <summary>Furthest finish or next-visit date, in days from today.</summary>
    public const int MaxDaysAhead = 365;

    /// <summary>The professional posts updates and changes the finish date once accepted and until the work is finished.</summary>
    public static bool AllowsUpdates(string status) => status is BookingStatus.Confirmed or BookingStatus.InProgress;

    /// <summary>Payments can be recorded from acceptance, including after completion (the final payment).</summary>
    public static bool AllowsPayments(string status) => status is BookingStatus.Confirmed or BookingStatus.InProgress or BookingStatus.Completed;
}

public static class PaymentMethods
{
    public static readonly IReadOnlySet<string> All = new HashSet<string> { "cash", "upi", "bank_transfer", "other" };
}

/// <summary>
/// The main quotation sets the price of the work; once a price is agreed, further quotations are extra work and each
/// accepted one is added to it.
/// </summary>
public static class QuotationKinds
{
    public const string Main = "main";
    public const string Extra = "extra";

    public static string For(long? agreedAmountPaise) => agreedAmountPaise is null ? Main : Extra;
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

/// <summary>
/// The discount a welcome offer gives on a booking's final total: a percent (rounded down, at most the cap when there
/// is one) or a flat amount, never more than the total, and nothing when the total is below the offer's minimum.
/// </summary>
public static class OfferDiscount
{
    public const string Percent = "percent";
    public const string Flat = "flat";

    public static long Calculate(string discountKind, int? percentOff, long? flatOffPaise, long? maxDiscountPaise, long minBookingPaise,
        long totalPaise)
    {
        if (totalPaise <= 0 || totalPaise < minBookingPaise) return 0;
        var discount = discountKind switch
        {
            Percent when percentOff is { } percent => totalPaise * percent / 100,
            Flat when flatOffPaise is { } flat => flat,
            _ => 0,
        };
        if (discountKind == Percent && maxDiscountPaise is { } cap) discount = Math.Min(discount, cap);
        return Math.Clamp(discount, 0, totalPaise);
    }
}
