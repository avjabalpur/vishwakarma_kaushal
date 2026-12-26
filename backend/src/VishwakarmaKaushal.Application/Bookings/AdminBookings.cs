using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// Admins see every booking (with both sides' contacts and its history) and cancel an open one when needed, for example
/// after a complaint. Cancelling needs a reason, tells both sides and is audited (entity_type "booking").
/// </summary>
public sealed class AdminBookings(
    IBookingRepository bookings,
    ICommissionRepository commission,
    IFileStorage files,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    private static readonly HashSet<string> Statuses =
    [
        BookingStatus.Requested, BookingStatus.Confirmed, BookingStatus.InProgress, BookingStatus.Completed,
        BookingStatus.Declined, BookingStatus.Cancelled, BookingStatus.Expired,
    ];

    /// <summary>A status other than a known one means all; the list query holds the search and sort.</summary>
    public Task<PagedResult<AdminBookingListItem>> ListAsync(string? status, string? view, ListQuery list, PageRequest page, CancellationToken ct) =>
        bookings.ListForAdminAsync(
            status is not null && Statuses.Contains(status) ? status : null,
            view is not null && AdminBookingViews.All.Contains(view) ? view : null,
            BookingTime.TodayInIndia(clock.UtcNow),
            list,
            page,
            ct);

    /// <summary>How many bookings are current, upcoming, past and overdue today (India's date).</summary>
    public Task<AdminBookingCounts> CountsAsync(CancellationToken ct) => bookings.CountForAdminAsync(BookingTime.TodayInIndia(clock.UtcNow), ct);

    public async Task<Result<AdminBookingView>> GetAsync(Guid bookingId, CancellationToken ct)
    {
        var found = await bookings.GetDetailAsync(bookingId, ct).ConfigureAwait(false);
        if (found is not { } f) return BookingErrors.NotFound;

        var events = await bookings.GetEventsAsync(bookingId, f.CustomerId, f.ProviderUserId, ct).ConfigureAwait(false);
        var fee = await commission.GetBookingFeeAsync(bookingId, ct).ConfigureAwait(false);
        return new AdminBookingView(BookingViews.WithWorker(f.Detail) with
        {
            Viewer = "admin",
            CompletionCode = null,
            StartCode = null,
            PlatformFee = fee,
        }, events);
    }

    /// <summary>Cancels a booking that is waiting, confirmed or in progress. Both sides are told why.</summary>
    public async Task<Result> CancelAsync(Guid bookingId, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var text = reason?.Trim();
        if (text is not { Length: >= 5 and <= 500 }) return BookingErrors.AdminReasonRequired;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null) return BookingErrors.NotFound;
        if (!BookingStatus.Active.Contains(booking.Status)) return BookingErrors.WrongStatus;

        await bookings.CancelAsync(bookingId, "admin", text, now, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Cancelled, adminId, text, now, ct).ConfigureAwait(false);
        // Both sides get it; viewer says which booking page to open.
        await notifications.AddAsync(booking.CustomerId, "booking.cancelled_by_admin",
            new { bookingId, code = booking.Code, reason = text, viewer = "customer" }, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.ProviderUserId, "booking.cancelled_by_admin",
            new { bookingId, code = booking.Code, reason = text, viewer = "provider" }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "booking.cancelled", "booking", bookingId,
            new { fromStatus = booking.Status, reason = text }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result<BookingPhotoFile>> OpenPhotoAsync(Guid bookingId, Guid fileId, CancellationToken ct)
    {
        var photo = await bookings.GetPhotoAsync(bookingId, fileId, ct).ConfigureAwait(false);
        if (photo is not { } p) return BookingErrors.NotFound;

        var stream = await files.OpenReadAsync(p.StorageKey, ct).ConfigureAwait(false);
        return stream is null ? BookingErrors.NotFound : new BookingPhotoFile(stream, p.ContentType);
    }
}
