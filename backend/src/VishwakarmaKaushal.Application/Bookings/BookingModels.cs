using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Reviews;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// What the customer fills in to book a professional's service. PreferredSlots: every 2-hour slot that suits them
/// (08-10, 10-12, 12-14, 14-16, 16-18, 18-20); the professional confirms one.
/// </summary>
public sealed record BookingInput(Guid ProviderServiceId, Guid AddressId, DateOnly ScheduledDate, IReadOnlyList<string?>? PreferredSlots,
    string? Note);

/// <summary>
/// Another date and slot the professional suggested. Status: submitted (waiting for the customer), accepted, declined,
/// or withdrawn (replaced, or the booking moved on).
/// </summary>
public sealed record BookingTimeProposal(
    Guid Id,
    DateOnly ScheduledDate,
    string TimeSlot,
    string? Note,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RespondedAt);

/// <summary>Amount in paise (₹1 = 100). ExpectedFinishDate: only on the main quotation (the first price).</summary>
public sealed record QuotationInput(long AmountPaise, bool IncludesMaterial, string? Notes, DateOnly? ExpectedFinishDate = null);

/// <summary>
/// A quotation on a booking. Kind: main (the price of the work) or extra (more work, added to it). Status: submitted
/// (waiting for the customer), accepted or declined.
/// </summary>
public sealed record BookingQuotation(
    Guid Id,
    string Kind,
    long AmountPaise,
    bool IncludesMaterial,
    string? Notes,
    DateOnly? ExpectedFinishDate,
    string Status,
    DateTimeOffset CreatedAt);

/// <summary>Kind: request (the customer's), before or after (the professional's).</summary>
public sealed record BookingPhoto(Guid FileId, string Kind);

/// <summary>A photo for a work update, already read and checked.</summary>
public sealed record UpdatePhoto(string StorageKey, string ContentType, long SizeBytes);

/// <summary>
/// A note from the professional while the work goes on. Kind: progress, or finish_date (the expected finish date
/// changed; the note is the reason).
/// </summary>
public sealed record BookingUpdate(
    Guid Id,
    string Kind,
    string Note,
    DateOnly? NextVisitDate,
    DateOnly? NewFinishDate,
    DateTimeOffset CreatedAt,
    IReadOnlyList<Guid> PhotoIds);

/// <summary>A payment the professional recorded. Status: pending (customer to confirm), confirmed or disputed.</summary>
public sealed record BookingPayment(Guid Id, long AmountPaise, string Method, string? Note, string Status, DateTimeOffset CreatedAt);

/// <summary>Method: cash, upi, bank_transfer or other.</summary>
public sealed record PaymentInput(long AmountPaise, string? Method, string? Note);

/// <summary>
/// A row in "my bookings". CounterpartName: the professional (a business: its business name) for a customer, the customer for a professional.
/// TimeSlot: the confirmed slot (null until confirmed); PreferredSlots: the slots the customer chose.
/// </summary>
public sealed record BookingListItem(
    Guid Id,
    string Code,
    string Status,
    string ServiceNameEn,
    string ServiceNameHi,
    string? CounterpartName,
    DateOnly ScheduledDate,
    string? TimeSlot,
    IReadOnlyList<string> PreferredSlots,
    string City,
    string? Locality,
    bool QuotationWaiting,
    bool TimeProposalWaiting,
    long? TotalPaise,
    DateOnly? ExpectedFinishDate,
    DateTimeOffset CreatedAt);

/// <summary>
/// One booking as its customer or professional sees it (Viewer: customer or provider). Phone numbers and the exact
/// address are null until the professional accepts. CompletionCode is only for the customer, while the work is open.
/// Reviews: the two-way ratings for the viewer (their own, the other side's, and the other side's average rating).
/// TimeSlot is the confirmed slot (null until confirmed); PreferredSlots the slots the customer chose; RespondBy when
/// a waiting request expires. For the professional only, while the booking is open: FullSlots (of the preferred
/// slots, those already full with other confirmed jobs) and OngoingJobs (their other open jobs running on that date).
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
    string ServiceSlug,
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
    string? TimeSlot,
    IReadOnlyList<string> PreferredSlots,
    DateTimeOffset? RespondBy,
    DateOnly? ExpectedFinishDate,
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
    DateTimeOffset? ExpiredAt,
    IReadOnlyList<BookingTimeProposal> TimeProposals,
    IReadOnlyList<BookingQuotation> Quotations,
    IReadOnlyList<BookingPhoto> Photos,
    IReadOnlyList<BookingUpdate> Updates,
    IReadOnlyList<BookingPayment> Payments,
    long PaidPaise,
    BookingOffer? Offer = null,
    long? CreditPaise = null,
    BookingReviewState? Reviews = null,
    IReadOnlyList<string>? FullSlots = null,
    int? OngoingJobs = null,
    string ProviderAccountType = "individual",
    BookingWorker? Worker = null,
    int? WorkerChangesLeft = null,
    IReadOnlyList<BookingWorker>? WorkerHistory = null,
    string? StartCode = null,
    Commission.BookingPlatformFee? PlatformFee = null,
    Commission.CommissionRule? FeeRule = null,
    DateTimeOffset? DeclinedAt = null,
    DateTimeOffset? CancelledAt = null);

/// <summary>
/// A worker a business named for a booking (docs/architecture/business-accounts.md). Status: pending (waiting for the
/// customer), confirmed, change_requested (the customer asked for someone else; CustomerNote is their reason) or
/// replaced (the business named someone else). Phone is hidden once the booking has ended.
/// </summary>
public sealed record BookingWorker(
    Guid Id,
    string Name,
    string? Phone,
    string Status,
    string? CustomerNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RespondedAt);

/// <summary>
/// The welcome offer kept on a booking and its terms. DiscountPaise: set at completion (0 when the total was below
/// the minimum); the customer pays the total less this, and the platform pays it to the professional.
/// </summary>
public sealed record BookingOffer(
    string NameEn,
    string? NameHi,
    string DiscountKind,
    int? PercentOff,
    long? FlatOffPaise,
    long? MaxDiscountPaise,
    long MinBookingPaise,
    long? DiscountPaise);

/// <summary>A welcome offer's discount terms.</summary>
public sealed record OfferTerms(Guid Id, string DiscountKind, int? PercentOff, long? FlatOffPaise, long? MaxDiscountPaise, long MinBookingPaise)
{
    public long DiscountOn(long totalPaise) =>
        OfferDiscount.Calculate(DiscountKind, PercentOff, FlatOffPaise, MaxDiscountPaise, MinBookingPaise, totalPaise);
}

/// <summary>One booking in the admin list, with both sides' names and phone numbers.</summary>
public sealed record AdminBookingListItem(
    Guid Id,
    string Code,
    string Status,
    string ServiceNameEn,
    string ServiceNameHi,
    string? CustomerName,
    string CustomerPhone,
    Guid ProviderId,
    string? ProviderName,
    string ProviderPhone,
    DateOnly ScheduledDate,
    string? TimeSlot,
    string City,
    long? TotalPaise,
    DateTimeOffset CreatedAt,
    bool Overdue = false);

/// <summary>
/// The admin booking list views. Current: in progress, or waiting / confirmed and due today or overdue. Upcoming: waiting
/// or confirmed for a later day. Past: completed, declined, cancelled or expired.
/// </summary>
public static class AdminBookingViews
{
    public const string Current = "current";
    public const string Upcoming = "upcoming";
    public const string Past = "past";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Current, Upcoming, Past };
}

/// <summary>How many bookings each admin view holds; Overdue: open bookings whose day has passed without starting.</summary>
public sealed record AdminBookingCounts(int Current, int Upcoming, int Past, int Overdue);

/// <summary>A status change in a booking's history. Actor: customer, provider or admin (anyone else).</summary>
public sealed record AdminBookingEvent(string? FromStatus, string ToStatus, string Actor, string? ActorName, string? Note, DateTimeOffset CreatedAt);

/// <summary>
/// A booking as an admin sees it: everything both sides see, with both phone numbers and the full address (never the
/// completion code), and its status history.
/// </summary>
public sealed record AdminBookingView(BookingDetail Booking, IReadOnlyList<AdminBookingEvent> Events);

/// <summary>
/// A professional's service the customer may book right now, with its price and the professional's visit charge, both
/// copied onto the booking.
/// </summary>
public sealed record BookableService(
    Guid ProviderId,
    Guid ProviderUserId,
    Guid CategoryId,
    string PricingType,
    long? PriceMinPaise,
    long? PriceMaxPaise,
    string? Unit,
    long? VisitFeeWaivedAbovePaise,
    long? VisitFeePaise = null);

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
    int CompletionAttempts,
    DateOnly ScheduledDate,
    string? TimeSlot,
    IReadOnlyList<string> PreferredSlots,
    string ProviderAccountType = "individual",
    string? StartCode = null,
    int StartAttempts = 0)
{
    public bool IsBusiness => ProviderAccountType == Domain.Providers.AccountTypes.Business;

    /// <summary>
    /// The worker confirmation and start code apply: a business booking confirmed while it was a business (it got a start
    /// code). A booking confirmed before an admin switched the account to business starts as before.
    /// </summary>
    public bool UsesStartCode => IsBusiness && StartCode is not null;
}

/// <summary>
/// Payments recorded on a booking. RecordedPaise leaves out the ones the customer disputed. FinalPayablePaise: what the
/// customer owes after completion (the total less the welcome offer and booking credit); null before that.
/// </summary>
public sealed record BookingPaymentSummary(int Count, long RecordedPaise, long? FinalPayablePaise);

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
    IReadOnlyList<string> PreferredSlots,
    DateTimeOffset RespondBy,
    string? Note,
    DateTimeOffset Now,
    Guid? OfferId = null);

public static class BookingErrors
{
    public static readonly Error NotFound = Error.NotFound("booking.not_found", "Booking not found.");

    public static readonly Error AdminReasonRequired = Error.Validation(
        "booking.admin_reason_required", "Give a reason of 5 to 500 characters; both sides will see it.");

    public static readonly Error ServiceUnavailable = Error.Validation(
        "booking.service_unavailable",
        "This professional cannot take this booking at the moment (not available, or does not serve this address's city). Choose another professional.");

    public static readonly Error AddressInvalid = Error.Validation(
        "booking.address_invalid", "Choose one of your saved addresses in a city we serve.");

    public static readonly Error Invalid = Error.Validation(
        "booking.invalid",
        "Choose a date from today up to 60 days ahead and at least one time; keep the description under 1000 characters.");

    public static readonly Error SlotsUnavailable = Error.Conflict(
        "booking.slots_unavailable",
        "One or more of the times you chose is no longer free (the professional is busy, away, or the time has passed). Choose another time or another professional.");

    public static readonly Error SlotFull = Error.Conflict(
        "booking.slot_full", "This time is already full with other confirmed jobs. Choose another time, or suggest one to the customer.");

    public static readonly Error SlotNotOffered = Error.Validation(
        "booking.slot_not_offered", "Choose one of the times the customer picked, or suggest another time.");

    public static readonly Error InvalidProposal = Error.Validation(
        "booking.invalid_proposal",
        "Choose a date from today up to 60 days ahead and a time that has not started yet, different from the booked time; keep the note under 500 characters.");

    public static readonly Error NoProposalWaiting = Error.Conflict(
        "booking.no_proposal_waiting", "There is no suggested time waiting for your answer.");

    public static readonly Error ProposalPassed = Error.Conflict(
        "booking.proposal_passed", "The suggested time has already started. Ask the professional for another time.");

    public static readonly Error OwnService = Error.Validation("booking.own_service", "You cannot book your own service.");

    public static readonly Error TooManyOpen = Error.Conflict(
        "booking.too_many_open", "You have too many bookings waiting for a reply. Wait for a reply or cancel one before booking again.");

    public static readonly Error AlreadyRequested = Error.Conflict(
        "booking.already_requested", "You have already sent this request to the professional. You can see it in your bookings.");

    public static readonly Error OnboardingRequired = Error.Forbidden(
        "booking.onboarding_required", "Enter your name and accept the terms of use and privacy policy before booking.");

    public static readonly Error WrongStatus = Error.Conflict(
        "booking.wrong_status", "This booking has moved on, so this action is not possible now. Refresh the page.");

    public static readonly Error ReasonRequired = Error.Validation("booking.reason_required", "Tell us the reason (up to 500 characters).");

    public static readonly Error InvalidQuotation = Error.Validation(
        "booking.invalid_quotation", "Enter an amount from ₹1 to ₹1,00,00,000; keep the note under 1000 characters.");

    public static readonly Error ExtraNeedsWork = Error.Conflict(
        "booking.extra_needs_work", "Extra work can be priced once the work has started.");

    public static readonly Error InvalidUpdate = Error.Validation(
        "booking.invalid_update",
        "Write a short note (up to 1000 characters); dates must be from today up to a year ahead; add up to 3 JPG, PNG or WebP photos of up to 5 MB.");

    public static readonly Error TooManyUpdates = Error.Validation("booking.too_many_updates", "This booking has reached the limit of updates.");

    public static readonly Error InvalidPayment = Error.Validation(
        "booking.invalid_payment", "Enter an amount from ₹1 to ₹1,00,00,000 and how it was paid; keep the note under 300 characters.");

    public static readonly Error PaymentTooLarge = Error.Validation(
        "booking.payment_too_large",
        "This is more than what is left to pay on this booking. Check the amount; if there was extra work, add it to the booking first.");

    public static readonly Error TooManyPayments = Error.Validation("booking.too_many_payments", "This booking has reached the limit of payments.");

    public static readonly Error PaymentNotFound = Error.NotFound("booking.payment_not_found", "There is no payment waiting for your answer.");

    public static readonly Error NoQuotationWaiting = Error.Conflict(
        "booking.no_quotation_waiting", "There is no quotation waiting for your answer.");

    public static readonly Error PriceNotAgreed = Error.Conflict(
        "booking.price_not_agreed", "Send a quotation and wait for the customer to accept it before finishing the work.");

    public static readonly Error WrongCode = Error.Validation(
        "booking.wrong_code", "That code is not right. Ask the customer to read the 4-digit code in their booking.");

    public static readonly Error CodeReplaced = Error.Validation(
        "booking.code_replaced", "Too many wrong codes. The customer now has a new code in their booking; ask them for it.");

    public static readonly Error NotBusiness = Error.Conflict(
        "booking.not_business", "Only business accounts name a worker for a booking.");

    public static readonly Error InvalidWorker = Error.Validation(
        "booking.worker_invalid", "Enter the worker's name (2-100 characters) and a valid mobile number.");

    public static readonly Error NoWorkerWaiting = Error.Conflict(
        "booking.no_worker_waiting", "There is no worker waiting for your answer.");

    public static readonly Error WorkerChangesUsed = Error.Conflict(
        "booking.worker_changes_used",
        "You have already asked for someone else 3 times. Confirm this worker or cancel the booking.");

    public static readonly Error InvalidWorkerNote = Error.Validation(
        "booking.worker_note_invalid", "Keep the reason under 300 characters.");

    public static readonly Error WorkerNotConfirmed = Error.Conflict(
        "booking.worker_not_confirmed",
        "Name the worker you are sending and wait for the customer to confirm them before starting the work.");

    public static readonly Error WrongStartCode = Error.Validation(
        "booking.wrong_start_code", "That start code is not right. Ask the customer for the 4-digit start code in their booking.");

    public static readonly Error StartCodeReplaced = Error.Validation(
        "booking.start_code_replaced", "Too many wrong start codes. The customer now has a new start code in their booking; ask them for it.");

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

    /// <summary>
    /// Locks the customer until the transaction ends, so their bookings are created one at a time. False when they have
    /// not finished onboarding (name and accepted terms).
    /// </summary>
    Task<bool> LockCustomerAsync(Guid customerId, CancellationToken ct);

    /// <summary>True when a waiting request for the same service, address and date already has one of these slots.</summary>
    Task<bool> HasSameRequestAsync(Guid customerId, Guid providerServiceId, Guid addressId, DateOnly date, IReadOnlyList<string> slots,
        CancellationToken ct);

    Task<int> CountOpenRequestsAsync(Guid customerId, CancellationToken ct);

    /// <summary>Inserts the booking, copying the address from the saved address.</summary>
    Task CreateAsync(NewBooking booking, CancellationToken ct);

    /// <summary>The booking locked for update; null when it does not exist.</summary>
    Task<BookingState?> LockAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Records a status change. A null actor is the system (for example the expiry job).</summary>
    Task AddEventAsync(Guid bookingId, string? fromStatus, string toStatus, Guid? actorId, string? note, DateTimeOffset now, CancellationToken ct);

    /// <summary>Confirms the booking for this date and slot and withdraws a waiting suggested time.</summary>
    Task ConfirmAsync(Guid bookingId, DateOnly date, string slot, string completionCode, string? startCode, DateTimeOffset now,
        CancellationToken ct);

    /// <summary>Moves a confirmed booking to another date and slot.</summary>
    Task RescheduleAsync(Guid bookingId, DateOnly date, string slot, DateTimeOffset now, CancellationToken ct);

    /// <summary>Requests past their answer deadline, locked (rows another instance holds are skipped), oldest first.</summary>
    Task<IReadOnlyList<BookingState>> LockDueForExpiryAsync(DateTimeOffset now, int limit, CancellationToken ct);

    /// <summary>Ends a request nobody answered in time and withdraws a waiting suggested time.</summary>
    Task ExpireAsync(Guid bookingId, DateTimeOffset now, CancellationToken ct);

    /// <summary>The suggested time waiting for the customer's answer; null when there is none.</summary>
    Task<BookingTimeProposal?> GetWaitingTimeProposalAsync(Guid bookingId, CancellationToken ct);

    /// <summary>
    /// Withdraws a waiting suggested time and adds this one. A new <paramref name="respondBy"/> (requests only) moves
    /// the answer deadline.
    /// </summary>
    Task SubmitTimeProposalAsync(Guid bookingId, Guid proposedBy, DateOnly date, string slot, string? note, DateTimeOffset? respondBy,
        DateTimeOffset now, CancellationToken ct);

    Task RespondToTimeProposalAsync(Guid proposalId, bool accept, DateTimeOffset now, CancellationToken ct);

    Task DeclineAsync(Guid bookingId, string? reason, DateTimeOffset now, CancellationToken ct);

    Task CancelAsync(Guid bookingId, string cancelledBy, string reason, DateTimeOffset now, CancellationToken ct);

    /// <summary>Starts the work and clears the start code.</summary>
    Task StartAsync(Guid bookingId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Counts a wrong start code; when <paramref name="newCode"/> is set the code is replaced and the count reset.</summary>
    Task RecordWrongStartCodeAsync(Guid bookingId, string? newCode, CancellationToken ct);

    /// <summary>Every worker named for the booking, oldest first, with phone numbers.</summary>
    Task<IReadOnlyList<BookingWorker>> GetWorkersAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Marks the pending or confirmed worker (if any) replaced and adds this one, waiting for the customer.</summary>
    Task AssignWorkerAsync(Guid bookingId, string name, string phoneE164, Guid assignedBy, DateTimeOffset now, CancellationToken ct);

    /// <summary>Confirms the pending worker, or records that the customer asked for someone else.</summary>
    Task RespondToWorkerAsync(Guid workerId, bool confirm, string? note, DateTimeOffset now, CancellationToken ct);

    Task CompleteAsync(Guid bookingId, Guid providerId, long visitChargePaise, long totalPaise, long? offerDiscountPaise, DateTimeOffset now,
        CancellationToken ct);

    /// <summary>
    /// Every booking, newest first. Status filters when given; search matches the booking code, a phone number (last
    /// digits) or part of the customer's, professional's or business name.
    /// </summary>
    /// <summary>
    /// Bookings for admins. View (see <see cref="AdminBookingViews"/>) null: all, newest first; current and upcoming by
    /// schedule, soonest first; past by schedule, newest first; a sort in the list query replaces that order. Today is India's date.
    /// </summary>
    Task<PagedResult<AdminBookingListItem>> ListForAdminAsync(string? status, string? view, DateOnly today, ListQuery list, PageRequest page,
        CancellationToken ct);

    Task<AdminBookingCounts> CountForAdminAsync(DateOnly today, CancellationToken ct);

    /// <summary>A booking's status changes, oldest first, with who made each.</summary>
    Task<IReadOnlyList<AdminBookingEvent>> GetEventsAsync(Guid bookingId, Guid customerId, Guid providerUserId, CancellationToken ct);

    /// <summary>Keeps the referral booking credit used on a completed booking.</summary>
    Task SetCreditAsync(Guid bookingId, long creditPaise, CancellationToken ct);

    /// <summary>
    /// Welcome offers the customer can use on a new booking of this service in this city now: active, started, not
    /// ended, within the days after sign-up, for every service or this service (or its trade), for every city or this
    /// one, and still under the first-N-bookings limit.
    /// </summary>
    Task<IReadOnlyList<OfferTerms>> GetUsableOffersAsync(Guid customerId, Guid categoryId, Guid cityId, DateTimeOffset now, CancellationToken ct);

    /// <summary>The terms of the welcome offer kept on a booking; null when it has none.</summary>
    Task<OfferTerms?> GetBookingOfferAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Counts a wrong completion code; when <paramref name="newCode"/> is set the code is replaced and the count reset.</summary>
    Task RecordWrongCodeAsync(Guid bookingId, string? newCode, CancellationToken ct);

    /// <summary>The quotation waiting for the customer's answer; null when there is none.</summary>
    Task<BookingQuotation?> GetWaitingQuotationAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Withdraws a waiting quotation (it is being revised) and adds the new one of this kind.</summary>
    Task SubmitQuotationAsync(Guid bookingId, Guid providerId, string kind, QuotationInput input, DateTimeOffset now, CancellationToken ct);

    /// <summary>
    /// Accepts or declines the waiting quotation. Accepting a main quotation sets the agreed amount (and the expected
    /// finish date); accepting an extra adds its amount.
    /// </summary>
    Task RespondToQuotationAsync(Guid bookingId, BookingQuotation quotation, bool accept, DateTimeOffset now, CancellationToken ct);

    Task<int> CountUpdatesAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Adds an update with its photos; a finish_date update also changes the booking's expected finish date.</summary>
    Task AddUpdateAsync(Guid bookingId, Guid authorId, string kind, string note, DateOnly? nextVisitDate, DateOnly? newFinishDate,
        IReadOnlyList<UpdatePhoto> photos, DateTimeOffset now, CancellationToken ct);

    Task<BookingPaymentSummary> GetPaymentSummaryAsync(Guid bookingId, CancellationToken ct);

    Task AddPaymentAsync(Guid bookingId, Guid recordedBy, PaymentInput input, DateTimeOffset now, CancellationToken ct);

    /// <summary>Confirms or disputes a pending payment; false when there is no such pending payment on the booking.</summary>
    Task<bool> RespondToPaymentAsync(Guid bookingId, Guid paymentId, bool confirm, DateTimeOffset now, CancellationToken ct);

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
    Task<PagedResult<BookingListItem>> ListForCustomerAsync(Guid customerId, bool active, ListQuery list, PageRequest page, CancellationToken ct);

    Task<PagedResult<BookingListItem>> ListForProviderAsync(Guid providerId, bool active, ListQuery list, PageRequest page, CancellationToken ct);
}
