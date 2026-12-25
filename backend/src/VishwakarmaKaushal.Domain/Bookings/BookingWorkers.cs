namespace VishwakarmaKaushal.Domain.Bookings;

/// <summary>
/// The worker a business sends to a booking. The business names one after accepting (pending); the customer confirms
/// or asks for someone else (change_requested). A worker the business replaces becomes 'replaced'. One pending or
/// confirmed worker at a time; the work starts only with a confirmed worker and the customer's start code.
/// </summary>
public static class BookingWorkers
{
    public const string Pending = "pending";
    public const string Confirmed = "confirmed";
    public const string ChangeRequested = "change_requested";
    public const string Replaced = "replaced";

    /// <summary>How many times the customer can ask for someone else on one booking.</summary>
    public const int MaxChangeRequests = 3;

    /// <summary>Wrong start codes allowed before the customer's start code is replaced.</summary>
    public const int MaxStartCodeAttempts = 5;

    /// <summary>The business names or replaces the worker after accepting and until the work starts.</summary>
    public static bool AllowsAssignment(string bookingStatus) => bookingStatus is BookingStatus.Confirmed;
}
