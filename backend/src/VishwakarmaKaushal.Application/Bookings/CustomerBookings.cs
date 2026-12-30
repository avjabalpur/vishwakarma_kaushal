using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// The customer's side of a booking: book a professional, cancel, and answer the professional's quotation or
/// suggested time.
/// </summary>
public sealed class CustomerBookings(
    IBookingRepository bookings,
    IBookingScheduleRepository schedule,
    IAppSettings settings,
    INotificationWriter notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>
    /// Books a professional's service at one of the customer's saved addresses, for one date and every slot that suits
    /// the customer. Each slot must be free (not full, not a blocked day, not started). The customer must have finished
    /// onboarding (name and accepted terms). Returns the new booking's id.
    /// </summary>
    public async Task<Result<Guid>> CreateAsync(BookingInput input, CancellationToken ct)
    {
        var customerId = currentUser.RequireUserId();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var today = BookingTime.TodayInIndia(clock.UtcNow);
        var slots = TimeSlots.Normalize(input.PreferredSlots);
        if (slots is null || note is { Length: > 1000 }
            || input.ScheduledDate < today || input.ScheduledDate > today.AddDays(BookingTime.MaxDaysAhead))
        {
            return BookingErrors.Invalid;
        }

        var cityId = await bookings.GetAddressCityAsync(input.AddressId, customerId, ct).ConfigureAwait(false);
        if (cityId is null) return BookingErrors.AddressInvalid;

        var service = await bookings.GetBookableServiceAsync(input.ProviderServiceId, cityId.Value, ct).ConfigureAwait(false);
        if (service is null) return BookingErrors.ServiceUnavailable;
        if (service.ProviderUserId == customerId) return BookingErrors.OwnService;

        var now = clock.UtcNow;
        var capacity = await schedule.GetCapacityAsync(service.ProviderId, ct).ConfigureAwait(false);
        var loads = await schedule.GetSlotLoadAsync(service.ProviderId, input.ScheduledDate, input.ScheduledDate, null, ct).ConfigureAwait(false);
        var blocked = (await schedule.GetBlockedDatesAsync(service.ProviderId, input.ScheduledDate, input.ScheduledDate, ct).ConfigureAwait(false))
            .Count > 0;
        var states = SlotStates.ForDay(input.ScheduledDate, capacity, loads, blocked, now);
        if (states.Any(s => slots.Contains(s.Slot) && s.State != SlotStates.Available)) return BookingErrors.SlotsUnavailable;

        var maxOpen = await settings.GetInt64Async(AppSettingKeys.CustomerMaxOpenRequests, ct).ConfigureAwait(false);
        var responseHours = (int)await settings.GetInt64Async(AppSettingKeys.BookingResponseHours, ct).ConfigureAwait(false);
        var respondBy = BookingTime.RespondBy(now, responseHours, input.ScheduledDate, slots[^1]);
        var agreed = BookingPricing.InitialAgreedAmount(service.PricingType, service.PriceMinPaise);

        // The customer is locked first, so bookings sent at the same moment are counted one after another: the limit, the
        // same request twice and an offer's number of uses.
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        if (!await bookings.LockCustomerAsync(customerId, ct).ConfigureAwait(false)) return BookingErrors.OnboardingRequired;
        if (await bookings.HasSameRequestAsync(customerId, input.ProviderServiceId, input.AddressId, input.ScheduledDate, slots, ct).ConfigureAwait(false))
        {
            return BookingErrors.AlreadyRequested;
        }

        if (await bookings.CountOpenRequestsAsync(customerId, ct).ConfigureAwait(false) >= maxOpen) return BookingErrors.TooManyOpen;

        var offer = await BestOfferAsync(customerId, service, cityId.Value, agreed, now, ct).ConfigureAwait(false);
        var booking = new NewBooking(
            Guid.CreateVersion7(now),
            ShortCodes.New(),
            customerId,
            input.AddressId,
            input.ProviderServiceId,
            service,
            service.VisitFeePaise,
            agreed,
            input.ScheduledDate,
            slots,
            respondBy,
            note,
            now,
            offer?.Id);

        await bookings.CreateAsync(booking, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(booking.Id, null, BookingStatus.Requested, customerId, null, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(service.ProviderUserId, "booking.requested", new { bookingId = booking.Id, code = booking.Code }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return booking.Id;
    }

    /// <summary>
    /// The welcome offer to keep on a new booking: of the offers the customer can use for this service and city, the one
    /// giving the most on the listed price (the final total is not known yet); the newest when they are equal.
    /// </summary>
    private async Task<OfferTerms?> BestOfferAsync(Guid customerId, BookableService service, Guid cityId, long? agreedPaise,
        DateTimeOffset now, CancellationToken ct)
    {
        var offers = await bookings.GetUsableOffersAsync(customerId, service.CategoryId, cityId, now, ct).ConfigureAwait(false);
        var estimate = agreedPaise ?? service.PriceMaxPaise ?? service.PriceMinPaise ?? 0;
        return offers.Select((offer, index) => (offer, index))
            .OrderByDescending(o => o.offer.DiscountOn(estimate))
            .ThenBy(o => o.index)
            .Select(o => o.offer)
            .FirstOrDefault();
    }

    public Task<PagedResult<BookingListItem>> ListAsync(bool active, ListQuery list, PageRequest page, CancellationToken ct) =>
        bookings.ListForCustomerAsync(currentUser.RequireUserId(), active, list, page, ct);

    /// <summary>Cancels before the work has started. The professional is told.</summary>
    public async Task<Result> CancelAsync(Guid bookingId, string? reason, CancellationToken ct)
    {
        var customerId = currentUser.RequireUserId();
        var cleanReason = reason?.Trim();
        if (string.IsNullOrEmpty(cleanReason) || cleanReason.Length > 500) return BookingErrors.ReasonRequired;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.CustomerId != customerId) return BookingErrors.NotFound;
        if (!BookingStatus.CustomerCanCancel(booking.Status)) return BookingErrors.WrongStatus;

        await bookings.CancelAsync(bookingId, "customer", cleanReason, now, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Cancelled, customerId, cleanReason, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.ProviderUserId, "booking.cancelled_by_customer", new { bookingId, code = booking.Code, reason = cleanReason }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Accepts or declines the professional's waiting quotation. Accepting the main one fixes the price of the work;
    /// accepting extra work adds to it.
    /// </summary>
    public async Task<Result> RespondToQuotationAsync(Guid bookingId, bool accept, CancellationToken ct)
    {
        var customerId = currentUser.RequireUserId();
        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.CustomerId != customerId) return BookingErrors.NotFound;
        if (!BookingStatus.AllowsQuotation(booking.Status)) return BookingErrors.WrongStatus;

        var quotation = await bookings.GetWaitingQuotationAsync(bookingId, ct).ConfigureAwait(false);
        if (quotation is null) return BookingErrors.NoQuotationWaiting;

        await bookings.RespondToQuotationAsync(bookingId, quotation, accept, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.ProviderUserId, accept ? "booking.quotation_accepted" : "booking.quotation_declined",
            new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Answers the professional's suggested time. Accepting a suggestion on a request confirms the booking at that time;
    /// on a confirmed booking it moves the booking. Declining ends a request (the professional could not come at the
    /// customer's times) and leaves a confirmed booking at its time.
    /// </summary>
    public async Task<Result> RespondToTimeProposalAsync(Guid bookingId, bool accept, CancellationToken ct)
    {
        var customerId = currentUser.RequireUserId();
        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.CustomerId != customerId) return BookingErrors.NotFound;
        if (!BookingStatus.AllowsTimeProposal(booking.Status)) return BookingErrors.WrongStatus;

        var proposal = await bookings.GetWaitingTimeProposalAsync(bookingId, ct).ConfigureAwait(false);
        if (proposal is null) return BookingErrors.NoProposalWaiting;

        var notification = "booking.time_declined";
        if (accept)
        {
            if (BookingTime.SlotStart(proposal.ScheduledDate, proposal.TimeSlot) <= now) return BookingErrors.ProposalPassed;

            var capacity = await schedule.LockCapacityAsync(booking.ProviderId, ct).ConfigureAwait(false);
            var loads = await schedule.GetSlotLoadAsync(booking.ProviderId, proposal.ScheduledDate, proposal.ScheduledDate, bookingId, ct)
                .ConfigureAwait(false);
            if (loads.Where(l => l.Slot == proposal.TimeSlot).Sum(l => l.Count) >= capacity) return BookingErrors.SlotFull;

            await bookings.RespondToTimeProposalAsync(proposal.Id, true, now, ct).ConfigureAwait(false);
            if (booking.Status == BookingStatus.Requested)
            {
                await bookings.ConfirmAsync(bookingId, proposal.ScheduledDate, proposal.TimeSlot, BookingTime.NewCompletionCode(),
                    booking.IsBusiness ? BookingTime.NewCompletionCode() : null, now, ct).ConfigureAwait(false);
                await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Confirmed, customerId, "suggested time accepted", now, ct)
                    .ConfigureAwait(false);
            }
            else
            {
                await bookings.RescheduleAsync(bookingId, proposal.ScheduledDate, proposal.TimeSlot, now, ct).ConfigureAwait(false);
            }

            notification = "booking.time_accepted";
        }
        else
        {
            await bookings.RespondToTimeProposalAsync(proposal.Id, false, now, ct).ConfigureAwait(false);
            if (booking.Status == BookingStatus.Requested)
            {
                const string reason = "The customer did not accept the suggested time.";
                await bookings.CancelAsync(bookingId, "customer", reason, now, ct).ConfigureAwait(false);
                await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Cancelled, customerId, reason, now, ct).ConfigureAwait(false);
            }
        }

        await notifications.AddAsync(booking.ProviderUserId, notification, new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Confirms that a payment the professional recorded was made, or disputes it.</summary>
    /// <summary>
    /// Answers the worker a business named: confirm, or ask for someone else (an optional reason; up to 3 times per
    /// booking). The business is told either way.
    /// </summary>
    public async Task<Result> RespondToWorkerAsync(Guid bookingId, bool confirm, string? note, CancellationToken ct)
    {
        var clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (clean is { Length: > 300 }) return BookingErrors.InvalidWorkerNote;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.CustomerId != currentUser.RequireUserId()) return BookingErrors.NotFound;
        if (!BookingWorkers.AllowsAssignment(booking.Status)) return BookingErrors.WrongStatus;

        var workers = await bookings.GetWorkersAsync(bookingId, ct).ConfigureAwait(false);
        if (workers.Count == 0 || workers[^1].Status != BookingWorkers.Pending) return BookingErrors.NoWorkerWaiting;
        if (!confirm && workers.Count(w => w.Status == BookingWorkers.ChangeRequested) >= BookingWorkers.MaxChangeRequests)
        {
            return BookingErrors.WorkerChangesUsed;
        }

        await bookings.RespondToWorkerAsync(workers[^1].Id, confirm, confirm ? null : clean, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.ProviderUserId, confirm ? "booking.worker_confirmed" : "booking.worker_change_requested",
            new { bookingId, code = booking.Code, worker = workers[^1].Name, reason = confirm ? null : clean }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> RespondToPaymentAsync(Guid bookingId, Guid paymentId, bool confirm, CancellationToken ct)
    {
        var customerId = currentUser.RequireUserId();
        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.CustomerId != customerId) return BookingErrors.NotFound;

        if (!await bookings.RespondToPaymentAsync(bookingId, paymentId, confirm, now, ct).ConfigureAwait(false)) return BookingErrors.PaymentNotFound;
        await notifications.AddAsync(booking.ProviderUserId, confirm ? "booking.payment_confirmed" : "booking.payment_disputed",
            new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}
