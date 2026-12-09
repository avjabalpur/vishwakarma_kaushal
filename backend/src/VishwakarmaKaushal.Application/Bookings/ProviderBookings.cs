using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// The professional's side of a booking: accept or decline, start the work, send a quotation, and finish with the
/// customer's 4-digit code. Every step is checked against the signed-in professional's own bookings.
/// </summary>
public sealed class ProviderBookings(
    IBookingRepository bookings,
    IProviderRepository providers,
    INotificationWriter notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Wrong completion codes allowed before the customer's code is replaced.</summary>
    public const int MaxCodeAttempts = 5;

    /// <summary>Largest quotation: ₹1,00,00,000.</summary>
    public const long MaxQuotationPaise = 1_00_00_000L * 100;

    public async Task<Result<PagedResult<BookingListItem>>> ListAsync(bool active, int? page, CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        return await bookings.ListForProviderAsync(providerId.Value, active, new PageRequest(page, 20), ct).ConfigureAwait(false);
    }

    public Task<Result> AcceptAsync(Guid bookingId, CancellationToken ct) =>
        ChangeAsync(bookingId, BookingStatus.Requested, BookingStatus.Confirmed, "booking.confirmed", null,
            (b, now) => bookings.ConfirmAsync(b.Id, BookingTime.NewCompletionCode(), now, ct), ct);

    public Task<Result> DeclineAsync(Guid bookingId, string? reason, CancellationToken ct)
    {
        var clean = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (clean is { Length: > 500 }) return Task.FromResult<Result>(BookingErrors.ReasonRequired);
        return ChangeAsync(bookingId, BookingStatus.Requested, BookingStatus.Declined, "booking.declined", clean,
            (b, now) => bookings.DeclineAsync(b.Id, clean, now, ct), ct);
    }

    /// <summary>The professional has arrived and starts (or inspects) the work.</summary>
    public Task<Result> StartAsync(Guid bookingId, CancellationToken ct) =>
        ChangeAsync(bookingId, BookingStatus.Confirmed, BookingStatus.InProgress, "booking.started", null,
            (b, now) => bookings.StartAsync(b.Id, now, ct), ct);

    /// <summary>Cancels an accepted booking before the work starts. A reason is required; the customer is told.</summary>
    public Task<Result> CancelAsync(Guid bookingId, string? reason, CancellationToken ct)
    {
        var clean = reason?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > 500) return Task.FromResult<Result>(BookingErrors.ReasonRequired);
        return ChangeAsync(bookingId, BookingStatus.Confirmed, BookingStatus.Cancelled, "booking.cancelled_by_provider", clean,
            (b, now) => bookings.CancelAsync(b.Id, "provider", clean, now, ct), ct);
    }

    /// <summary>Sends the price of the work. A waiting quotation is replaced; none can follow an accepted one.</summary>
    public async Task<Result> SendQuotationAsync(Guid bookingId, QuotationInput input, CancellationToken ct)
    {
        var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        if (input.AmountPaise is < 100 or > MaxQuotationPaise || notes is { Length: > 1000 }) return BookingErrors.InvalidQuotation;

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (!BookingStatus.AllowsQuotation(booking.Status)) return BookingErrors.WrongStatus;

        var live = await bookings.GetLiveQuotationAsync(bookingId, ct).ConfigureAwait(false);
        if (live is { Status: "accepted" }) return BookingErrors.QuotationAlreadyAccepted;

        await bookings.SubmitQuotationAsync(bookingId, providerId, input with { Notes = notes }, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.quotation_sent", new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Finishes the work with the code the customer reads out. The price must be agreed (except a per-visit booking,
    /// which can end with the visit only). After 5 wrong codes the customer gets a new code.
    /// </summary>
    public async Task<Result> CompleteAsync(Guid bookingId, string? code, CancellationToken ct)
    {
        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (booking.Status != BookingStatus.InProgress) return BookingErrors.WrongStatus;

        var charges = BookingPricing.Settle(booking.PricingType, booking.VisitFeePaise, booking.VisitFeeWaivedAbovePaise, booking.AgreedAmountPaise);
        if (charges is null) return BookingErrors.PriceNotAgreed;

        if (code?.Trim() != booking.CompletionCode)
        {
            var replace = booking.CompletionAttempts + 1 >= MaxCodeAttempts;
            await bookings.RecordWrongCodeAsync(bookingId, replace ? BookingTime.NewCompletionCode() : null, ct).ConfigureAwait(false);
            if (replace)
            {
                await notifications.AddAsync(booking.CustomerId, "booking.code_replaced", new { bookingId, code = booking.Code }, ct)
                    .ConfigureAwait(false);
            }

            await transaction.CommitAsync(ct).ConfigureAwait(false);
            return replace ? BookingErrors.CodeReplaced : BookingErrors.WrongCode;
        }

        await bookings.CompleteAsync(bookingId, providerId, charges.VisitChargePaise, charges.TotalPaise, now, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Completed, currentUser.RequireUserId(), null, now, ct)
            .ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.completed", new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<(Guid ProviderId, Error? Error)> OwnProviderAsync(CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        return providerId is null ? (Guid.Empty, ProviderErrors.NotStarted) : (providerId.Value, null);
    }

    private async Task<Result> ChangeAsync(Guid bookingId, string from, string to, string notification, string? note,
        Func<BookingState, DateTimeOffset, Task> apply, CancellationToken ct)
    {
        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (booking.Status != from) return BookingErrors.WrongStatus;

        await apply(booking, now).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, from, to, currentUser.RequireUserId(), note, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, notification, new { bookingId, code = booking.Code, reason = note }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}
