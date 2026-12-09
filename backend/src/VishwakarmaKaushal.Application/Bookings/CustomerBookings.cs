using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>The customer's side of a booking: book a professional, cancel, and answer the professional's quotation.</summary>
public sealed class CustomerBookings(
    IBookingRepository bookings,
    INotificationWriter notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Most bookings a customer can have waiting for a professional's answer.</summary>
    public const int MaxOpenRequests = 10;

    /// <summary>Books a professional's service at one of the customer's saved addresses. Returns the new booking's id.</summary>
    public async Task<Result<Guid>> CreateAsync(BookingInput input, CancellationToken ct)
    {
        var customerId = currentUser.RequireUserId();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var today = BookingTime.TodayInIndia(clock.UtcNow);
        if (input.TimeSlot is null || !TimeSlots.All.Contains(input.TimeSlot) || note is { Length: > 1000 }
            || input.ScheduledDate < today || input.ScheduledDate > today.AddDays(BookingTime.MaxDaysAhead))
        {
            return BookingErrors.Invalid;
        }

        var cityId = await bookings.GetAddressCityAsync(input.AddressId, customerId, ct).ConfigureAwait(false);
        if (cityId is null) return BookingErrors.AddressInvalid;

        var service = await bookings.GetBookableServiceAsync(input.ProviderServiceId, cityId.Value, ct).ConfigureAwait(false);
        if (service is null) return BookingErrors.ServiceUnavailable;
        if (service.ProviderUserId == customerId) return BookingErrors.OwnService;

        if (await bookings.CountOpenRequestsAsync(customerId, ct).ConfigureAwait(false) >= MaxOpenRequests) return BookingErrors.TooManyOpen;

        var now = clock.UtcNow;
        var isPerVisit = service.PricingType == PricingTypes.PerVisit;
        var booking = new NewBooking(
            Guid.CreateVersion7(now),
            ShortCodes.New(),
            customerId,
            input.AddressId,
            input.ProviderServiceId,
            service,
            isPerVisit ? service.PriceMinPaise : null,
            BookingPricing.InitialAgreedAmount(service.PricingType, service.PriceMinPaise),
            input.ScheduledDate,
            input.TimeSlot,
            note,
            now);

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            await bookings.CreateAsync(booking, ct).ConfigureAwait(false);
            await bookings.AddEventAsync(booking.Id, null, BookingStatus.Requested, customerId, null, now, ct).ConfigureAwait(false);
            await notifications.AddAsync(service.ProviderUserId, "booking.requested", new { bookingId = booking.Id, code = booking.Code }, ct)
                .ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        return booking.Id;
    }

    public Task<PagedResult<BookingListItem>> ListAsync(bool active, int? page, CancellationToken ct) =>
        bookings.ListForCustomerAsync(currentUser.RequireUserId(), active, new PageRequest(page, 20), ct);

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

    /// <summary>Confirms that a payment the professional recorded was made, or disputes it.</summary>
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
