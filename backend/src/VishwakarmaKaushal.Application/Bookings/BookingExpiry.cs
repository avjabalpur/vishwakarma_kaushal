using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Bookings;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// Ends booking requests nobody answered by their deadline (the professional did not reply, or the customer did not
/// answer a suggested time) and tells both sides. Run by a background job; safe on several instances at once.
/// </summary>
public sealed class BookingExpiry(IBookingRepository bookings, INotificationWriter notifications, IUnitOfWork unitOfWork, IClock clock)
{
    /// <summary>Requests handled per transaction.</summary>
    public const int BatchSize = 50;

    /// <summary>Expires one batch of overdue requests; returns how many.</summary>
    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var due = await bookings.LockDueForExpiryAsync(now, BatchSize, ct).ConfigureAwait(false);
        foreach (var booking in due)
        {
            await bookings.ExpireAsync(booking.Id, now, ct).ConfigureAwait(false);
            await bookings.AddEventAsync(booking.Id, booking.Status, BookingStatus.Expired, null, "not answered in time", now, ct).ConfigureAwait(false);
            var data = new { bookingId = booking.Id, code = booking.Code };
            await notifications.AddAsync(booking.CustomerId, "booking.expired", data, ct).ConfigureAwait(false);
            await notifications.AddAsync(booking.ProviderUserId, "booking.request_expired", data, ct).ConfigureAwait(false);
        }

        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return due.Count;
    }
}
