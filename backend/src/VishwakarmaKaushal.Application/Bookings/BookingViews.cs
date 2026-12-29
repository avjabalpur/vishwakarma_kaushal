using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Reviews;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>A photo file to send back.</summary>
public sealed record BookingPhotoFile(Stream Content, string ContentType);

/// <summary>
/// What both sides of a booking share: the booking page and its photos. Only the booking's customer and professional
/// can open them; contacts and the exact address are hidden from the professional until they accept.
/// </summary>
public sealed class BookingViews(
    IBookingRepository bookings,
    IBookingScheduleRepository schedule,
    BookingReviewing reviewing,
    ICommissionRepository commission,
    ProviderCommission providerCommission,
    IFileStorage files,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result<BookingDetail>> GetAsync(Guid bookingId, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var found = await bookings.GetDetailAsync(bookingId, ct).ConfigureAwait(false);
        if (found is not { } f) return BookingErrors.NotFound;

        var shares = BookingStatus.SharesContacts(f.Detail.Status);
        if (f.CustomerId == userId)
        {
            var codeVisible = f.Detail.Status is BookingStatus.Confirmed or BookingStatus.InProgress;
            var reviews = await ReviewsAsync(f.Detail, ReviewAuthors.Customer, f.CustomerId, ct).ConfigureAwait(false);
            var withWorker = WithWorker(f.Detail);
            return withWorker with
            {
                Viewer = "customer",
                CustomerPhone = null,
                ProviderPhone = shares ? f.Detail.ProviderPhone : null,
                CompletionCode = codeVisible ? f.Detail.CompletionCode : null,
                // The start code is for the worker at the door: shown once the customer has confirmed who is coming.
                StartCode = f.Detail.Status == BookingStatus.Confirmed && withWorker.Worker?.Status == BookingWorkers.Confirmed
                    ? f.Detail.StartCode : null,
                WorkerHistory = null,
                Reviews = reviews,
            };
        }

        if (f.ProviderUserId == userId)
        {
            var reviews = await ReviewsAsync(f.Detail, ReviewAuthors.Provider, f.CustomerId, ct).ConfigureAwait(false);
            IReadOnlyList<string>? fullSlots = null;
            int? ongoing = null;
            if (f.Detail.Status is BookingStatus.Requested or BookingStatus.Confirmed)
            {
                // Help the professional answer: which of the customer's times are already full, and other jobs that
                // run on that day (multi-day work does not block slots).
                var date = f.Detail.ScheduledDate;
                var capacity = await schedule.GetCapacityAsync(f.Detail.ProviderId, ct).ConfigureAwait(false);
                var loads = await schedule.GetSlotLoadAsync(f.Detail.ProviderId, date, date, f.Detail.Id, ct).ConfigureAwait(false);
                fullSlots = f.Detail.PreferredSlots.Where(slot => loads.Where(l => l.Slot == slot).Sum(l => l.Count) >= capacity).ToList();
                ongoing = await schedule.CountOngoingJobsAsync(f.Detail.ProviderId, date, f.Detail.Id, ct).ConfigureAwait(false);
            }

            // The platform fee: the rule before accepting, what was charged once completed. Never shown to the customer.
            var fee = f.Detail.Status == BookingStatus.Completed
                ? await commission.GetBookingFeeAsync(f.Detail.Id, ct).ConfigureAwait(false) : null;
            var rule = f.Detail.Status is BookingStatus.Requested or BookingStatus.Confirmed or BookingStatus.InProgress
                ? await providerCommission.RuleAsync(f.Detail.ProviderAccountType, ct).ConfigureAwait(false) : null;

            return WithWorker(f.Detail) with
            {
                PlatformFee = fee,
                FeeRule = rule,
                FullSlots = fullSlots,
                OngoingJobs = ongoing,
                Viewer = "provider",
                ProviderPhone = null,
                CustomerPhone = shares ? f.Detail.CustomerPhone : null,
                AddressLine = shares ? f.Detail.AddressLine : null,
                Pincode = shares ? f.Detail.Pincode : null,
                CompletionCode = null,
                StartCode = null,
                Reviews = reviews,
            };
        }

        return BookingErrors.NotFound;
    }

    /// <summary>
    /// For a business booking: the current worker (the latest named; earlier ones were replaced or turned down) and how
    /// many times the customer can still ask for someone else. Worker phone numbers are hidden once the booking ended.
    /// </summary>
    internal static BookingDetail WithWorker(BookingDetail detail)
    {
        if (detail.WorkerHistory is not { } history) return detail;
        var open = BookingStatus.Active.Contains(detail.Status);
        var shown = open ? history : history.Select(w => w with { Phone = null }).ToList();
        var changes = history.Count(w => w.Status == BookingWorkers.ChangeRequested);
        return detail with
        {
            Worker = shown.Count == 0 ? null : shown[^1],
            WorkerChangesLeft = Math.Max(0, BookingWorkers.MaxChangeRequests - changes),
            WorkerHistory = shown,
        };
    }

    private Task<BookingReviewState> ReviewsAsync(BookingDetail detail, string viewer, Guid customerId, CancellationToken ct) =>
        reviewing.GetStateAsync(detail.Id, viewer, detail.Status, detail.CompletedAt, detail.ProviderId, customerId, ct);

    /// <summary>
    /// Adds a photo. The customer adds photos of the job until the work starts; the professional adds "before" photos
    /// once accepted and "after" photos while the work is in progress. Up to 5 of each kind.
    /// </summary>
    public async Task<Result> AddPhotoAsync(Guid bookingId, string? kind, Stream? content, long length, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        if (content is null || length is <= 0 or > FileRules.MaxPhotoBytes) return BookingErrors.InvalidPhoto;

        var found = await bookings.GetDetailAsync(bookingId, ct).ConfigureAwait(false);
        if (found is not { } f || (f.CustomerId != userId && f.ProviderUserId != userId)) return BookingErrors.NotFound;

        var status = f.Detail.Status;
        string photoKind;
        if (f.CustomerId == userId)
        {
            photoKind = BookingPhotoKinds.Request;
            if (status is not (BookingStatus.Requested or BookingStatus.Confirmed)) return BookingErrors.PhotoNotAllowed;
        }
        else
        {
            photoKind = kind ?? "";
            var allowed = photoKind switch
            {
                BookingPhotoKinds.Before => status is BookingStatus.Confirmed or BookingStatus.InProgress,
                BookingPhotoKinds.After => status is BookingStatus.InProgress,
                _ => false,
            };
            if (!allowed) return BookingErrors.PhotoNotAllowed;
        }

        if (await bookings.CountPhotosAsync(bookingId, photoKind, ct).ConfigureAwait(false) >= BookingPhotoKinds.MaxPerKind)
        {
            return BookingErrors.TooManyPhotos;
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
        if (buffer.Length is 0 or > FileRules.MaxPhotoBytes) return BookingErrors.InvalidPhoto;
        var contentType = FileRules.DetectContentType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (contentType is null || !FileRules.PhotoTypes.Contains(contentType)) return BookingErrors.InvalidPhoto;

        // The exact address is only shared after accepting, so a GPS location in the photo must not give it away.
        var stripped = ImageMetadata.Strip(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), contentType);
        if (stripped is null) return BookingErrors.InvalidPhoto;

        using var cleanPhoto = new MemoryStream(stripped, writable: false);
        var key = await files.SaveAsync(cleanPhoto, "bookings", ct).ConfigureAwait(false);
        try
        {
            await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
            await bookings.AddPhotoAsync(bookingId, userId, photoKind, key, contentType, stripped.Length, clock.UtcNow, ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            await files.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false); // don't leave an orphaned file
            throw;
        }

        return Result.Success();
    }

    /// <summary>Opens a photo of the booking for its customer or professional.</summary>
    public async Task<Result<BookingPhotoFile>> OpenPhotoAsync(Guid bookingId, Guid fileId, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var photo = await bookings.GetPhotoAsync(bookingId, fileId, ct).ConfigureAwait(false);
        if (photo is not { } p || (p.CustomerId != userId && p.ProviderUserId != userId)) return BookingErrors.NotFound;

        var stream = await files.OpenReadAsync(p.StorageKey, ct).ConfigureAwait(false);
        return stream is null ? BookingErrors.NotFound : new BookingPhotoFile(stream, p.ContentType);
    }
}
