using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>What the customer fills in to book a professional's service. TimeSlot: morning, afternoon, evening or flexible.</summary>
public sealed record BookingInput(Guid ProviderServiceId, Guid AddressId, DateOnly ScheduledDate, string? TimeSlot, string? Note);

/// <summary>Amount in paise (₹1 = 100).</summary>
public sealed record QuotationInput(long AmountPaise, bool IncludesMaterial, string? Notes);

/// <summary>The latest quotation on a booking. Status: submitted (waiting for the customer), accepted or declined.</summary>
public sealed record BookingQuotation(Guid Id, long AmountPaise, bool IncludesMaterial, string? Notes, string Status, DateTimeOffset CreatedAt);

/// <summary>Kind: request (the customer's), before or after (the professional's).</summary>
public sealed record BookingPhoto(Guid FileId, string Kind);

/// <summary>A row in "my bookings". CounterpartName: the professional for a customer, the customer for a professional.</summary>
public sealed record BookingListItem(
    Guid Id,
    string Code,
    string Status,
    string ServiceNameEn,
    string ServiceNameHi,
    string? CounterpartName,
    DateOnly ScheduledDate,
    string TimeSlot,
    string City,
    string? Locality,
    bool QuotationWaiting,
    long? TotalPaise,
    DateTimeOffset CreatedAt);

/// <summary>
/// One booking as its customer or professional sees it (Viewer: customer or provider). Phone numbers and the exact
/// address are null until the professional accepts. CompletionCode is only for the customer, while the work is open.
/// </summary>
public sealed record BookingDetail(
    Guid Id,
    string Code,
    string Status,
    string Viewer,
    Guid ProviderId,
    string? ProviderName,
    string? ProviderBusinessName,
    Guid? ProviderPhotoId,
    bool ProviderPmVishwakarma,
    string? ProviderPhone,
    string? CustomerName,
    string? CustomerPhone,
    Guid ServiceId,
    string ServiceNameEn,
    string ServiceNameHi,
    string PricingType,
    long? PriceMinPaise,
    long? PriceMaxPaise,
    string? Unit,
    long? VisitFeePaise,
    long? VisitFeeWaivedAbovePaise,
    string? AddressLine,
    string? Locality,
    string City,
    string? Pincode,
    DateOnly ScheduledDate,
    string TimeSlot,
    string? CustomerNote,
    long? AgreedAmountPaise,
    long? VisitChargePaise,
    long? TotalPaise,
    string? CompletionCode,
    string? CancelledBy,
    string? Reason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    BookingQuotation? Quotation,
    IReadOnlyList<BookingPhoto> Photos);

/// <summary>A professional's service the customer may book right now, with its price copied onto the booking.</summary>
public sealed record BookableService(
    Guid ProviderId,
    Guid ProviderUserId,
    Guid CategoryId,
    string PricingType,
    long? PriceMinPaise,
    long? PriceMaxPaise,
    string? Unit,
    long? VisitFeeWaivedAbovePaise);

/// <summary>The fields a status change needs, read with a row lock.</summary>
public sealed record BookingState(
    Guid Id,
    string Code,
    string Status,
    Guid CustomerId,
    Guid ProviderId,
    Guid ProviderUserId,
    string PricingType,
    long? VisitFeePaise,
    long? VisitFeeWaivedAbovePaise,
    long? AgreedAmountPaise,
    string? CompletionCode,
    int CompletionAttempts);

public sealed record NewBooking(
    Guid Id,
    string Code,
    Guid CustomerId,
    Guid AddressId,
    Guid ProviderServiceId,
    BookableService Service,
    long? VisitFeePaise,
    long? AgreedAmountPaise,
    DateOnly ScheduledDate,
    string TimeSlot,
    string? Note,
    DateTimeOffset Now);

public static class BookingErrors
{
    public static readonly Error NotFound = Error.NotFound("booking.not_found", "Booking not found.");

    public static readonly Error ServiceUnavailable = Error.Validation(
        "booking.service_unavailable",
        "This professional cannot take this booking at the moment (not available, or does not serve this address's city). Choose another professional.");

    public static readonly Error AddressInvalid = Error.Validation(
        "booking.address_invalid", "Choose one of your saved addresses in a city we serve.");

    public static readonly Error Invalid = Error.Validation(
        "booking.invalid",
        "Choose a date from today up to 60 days ahead and a time of day; keep the description under 1000 characters.");

    public static readonly Error OwnService = Error.Validation("booking.own_service", "You cannot book your own service.");

    public static readonly Error TooManyOpen = Error.Conflict(
        "booking.too_many_open", "You have 10 bookings waiting. Wait for a reply or cancel one before booking again.");

    public static readonly Error WrongStatus = Error.Conflict(
        "booking.wrong_status", "This booking has moved on, so this action is not possible now. Refresh the page.");

    public static readonly Error ReasonRequired = Error.Validation("booking.reason_required", "Tell us the reason (up to 500 characters).");

    public static readonly Error InvalidQuotation = Error.Validation(
        "booking.invalid_quotation", "Enter an amount from ₹1 to ₹1,00,00,000; keep the note under 1000 characters.");

    public static readonly Error QuotationAlreadyAccepted = Error.Conflict(
        "booking.quotation_accepted", "The customer has already accepted a quotation for this booking.");

    public static readonly Error NoQuotationWaiting = Error.Conflict(
        "booking.no_quotation_waiting", "There is no quotation waiting for your answer.");

    public static readonly Error PriceNotAgreed = Error.Conflict(
        "booking.price_not_agreed", "Send a quotation and wait for the customer to accept it before finishing the work.");

    public static readonly Error WrongCode = Error.Validation(
        "booking.wrong_code", "That code is not right. Ask the customer to read the 4-digit code in their booking.");

    public static readonly Error CodeReplaced = Error.Validation(
        "booking.code_replaced", "Too many wrong codes. The customer now has a new code in their booking; ask them for it.");

    public static readonly Error InvalidPhoto = Error.Validation("booking.invalid_photo", "Upload a JPG, PNG or WebP photo up to 5 MB.");

    public static readonly Error TooManyPhotos = Error.Validation("booking.too_many_photos", "You can add up to 5 photos here.");

    public static readonly Error PhotoNotAllowed = Error.Conflict(
        "booking.photo_not_allowed", "Photos cannot be added to this booking at this step.");
}

public interface IBookingRepository
{
    /// <summary>
    /// The service when it can be booked for an address in this city: the professional is approved, available and
    /// active, the service is active and offered in the city, and the professional travels that far. Null otherwise.
    /// </summary>
    Task<BookableService?> GetBookableServiceAsync(Guid providerServiceId, Guid cityId, CancellationToken ct);

    /// <summary>The live city of one of the customer's saved addresses; null when not theirs or not a live city.</summary>
    Task<Guid?> GetAddressCityAsync(Guid addressId, Guid customerId, CancellationToken ct);

    Task<int> CountOpenRequestsAsync(Guid customerId, CancellationToken ct);

    /// <summary>Inserts the booking, copying the address from the saved address.</summary>
    Task CreateAsync(NewBooking booking, CancellationToken ct);

    /// <summary>The booking locked for update; null when it does not exist.</summary>
    Task<BookingState?> LockAsync(Guid bookingId, CancellationToken ct);

    Task AddEventAsync(Guid bookingId, string? fromStatus, string toStatus, Guid actorId, string? note, DateTimeOffset now, CancellationToken ct);

    Task ConfirmAsync(Guid bookingId, string completionCode, DateTimeOffset now, CancellationToken ct);

    Task DeclineAsync(Guid bookingId, string? reason, DateTimeOffset now, CancellationToken ct);

    Task CancelAsync(Guid bookingId, string cancelledBy, string reason, DateTimeOffset now, CancellationToken ct);

    Task StartAsync(Guid bookingId, DateTimeOffset now, CancellationToken ct);

    Task CompleteAsync(Guid bookingId, Guid providerId, long visitChargePaise, long totalPaise, DateTimeOffset now, CancellationToken ct);

    /// <summary>Counts a wrong completion code; when <paramref name="newCode"/> is set the code is replaced and the count reset.</summary>
    Task RecordWrongCodeAsync(Guid bookingId, string? newCode, CancellationToken ct);

    /// <summary>The quotation waiting for an answer, or the accepted one; null when there is none.</summary>
    Task<BookingQuotation?> GetLiveQuotationAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Withdraws a waiting quotation (it is being revised) and adds the new one.</summary>
    Task SubmitQuotationAsync(Guid bookingId, Guid providerId, QuotationInput input, DateTimeOffset now, CancellationToken ct);

    /// <summary>Accepts or declines the waiting quotation; accepting sets the booking's agreed amount.</summary>
    Task RespondToQuotationAsync(Guid bookingId, Guid quotationId, bool accept, long amountPaise, DateTimeOffset now, CancellationToken ct);

    Task<int> CountPhotosAsync(Guid bookingId, string kind, CancellationToken ct);

    Task AddPhotoAsync(Guid bookingId, Guid userId, string kind, string storageKey, string contentType, long sizeBytes, DateTimeOffset now,
        CancellationToken ct);

    /// <summary>A photo of this booking with the booking's customer and professional user ids, or null.</summary>
    Task<(string StorageKey, string ContentType, Guid CustomerId, Guid ProviderUserId)?> GetPhotoAsync(Guid bookingId, Guid fileId,
        CancellationToken ct);

    /// <summary>
    /// The booking with names and contacts unmasked (callers mask by viewer), with its customer and professional user
    /// ids. Null when it does not exist.
    /// </summary>
    Task<(BookingDetail Detail, Guid CustomerId, Guid ProviderUserId)?> GetDetailAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Active: requested, confirmed or in progress (soonest first). Past: everything else (newest first).</summary>
    Task<PagedResult<BookingListItem>> ListForCustomerAsync(Guid customerId, bool active, PageRequest page, CancellationToken ct);

    Task<PagedResult<BookingListItem>> ListForProviderAsync(Guid providerId, bool active, PageRequest page, CancellationToken ct);
}
