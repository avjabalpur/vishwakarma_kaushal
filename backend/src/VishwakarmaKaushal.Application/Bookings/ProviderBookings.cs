using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// The professional's side of a booking: accept (choosing one of the customer's times), decline or suggest another
/// time, start the work, send a quotation, and finish with the customer's 4-digit code. Every step is checked against
/// the signed-in professional's own bookings.
/// </summary>
public sealed class ProviderBookings(
    IBookingRepository bookings,
    IBookingScheduleRepository schedule,
    IAppSettings settings,
    IProviderRepository providers,
    IFileStorage files,
    ReferralLifecycle referrals,
    CommissionCharging commission,
    ICommissionRepository commissionLedger,
    INotificationWriter notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Wrong completion codes allowed before the customer's code is replaced.</summary>
    public const int MaxCodeAttempts = 5;

    /// <summary>Largest quotation: ₹1,00,00,000.</summary>
    public const long MaxQuotationPaise = PricingTypes.MaxPricePaise;

    public async Task<Result<PagedResult<BookingListItem>>> ListAsync(bool active, ListQuery list, PageRequest page, CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        return await bookings.ListForProviderAsync(providerId.Value, active, list, page, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Accepts a request for one of the slots the customer chose (optional when they chose only one). The slot must not
    /// be over and must have room within the professional's jobs per slot.
    /// </summary>
    public async Task<Result> AcceptAsync(Guid bookingId, string? timeSlot, CancellationToken ct)
    {
        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;
        if (await NewWorkErrorAsync(providerId, ct).ConfigureAwait(false) is { } newWorkError) return newWorkError;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (booking.Status != BookingStatus.Requested) return BookingErrors.WrongStatus;

        var slot = timeSlot ?? (booking.PreferredSlots.Count == 1 ? booking.PreferredSlots[0] : null);
        if (slot is null || !booking.PreferredSlots.Contains(slot)) return BookingErrors.SlotNotOffered;
        if (BookingTime.SlotEnd(booking.ScheduledDate, slot) <= now) return BookingErrors.SlotNotOffered;

        var capacity = await schedule.LockCapacityAsync(providerId, ct).ConfigureAwait(false);
        var loads = await schedule.GetSlotLoadAsync(providerId, booking.ScheduledDate, booking.ScheduledDate, bookingId, ct).ConfigureAwait(false);
        if (loads.Where(l => l.Slot == slot).Sum(l => l.Count) >= capacity) return BookingErrors.SlotFull;

        // A business also gets a start code: the customer gives it to the worker at the door.
        var startCode = booking.IsBusiness ? BookingTime.NewCompletionCode() : null;
        await bookings.ConfirmAsync(bookingId, booking.ScheduledDate, slot, BookingTime.NewCompletionCode(), startCode, now, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Confirmed, currentUser.RequireUserId(), null, now, ct)
            .ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.confirmed", new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Suggests another date and slot: on a request, instead of accepting the customer's times (the answer deadline
    /// moves so the customer has time to reply); on a confirmed booking, to move it. The time must not have started,
    /// must have room, and replaces any suggestion still waiting. The customer accepts or declines it.
    /// </summary>
    public async Task<Result> ProposeTimeAsync(Guid bookingId, DateOnly date, string? timeSlot, string? note, CancellationToken ct)
    {
        var clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        var now = clock.UtcNow;
        var today = BookingTime.TodayInIndia(now);
        if (timeSlot is null || !TimeSlots.All.Contains(timeSlot) || clean is { Length: > 500 }
            || date < today || date > today.AddDays(BookingTime.MaxDaysAhead) || BookingTime.SlotStart(date, timeSlot) <= now)
        {
            return BookingErrors.InvalidProposal;
        }

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (!BookingStatus.AllowsTimeProposal(booking.Status)) return BookingErrors.WrongStatus;
        if (booking.Status == BookingStatus.Requested && await NewWorkErrorAsync(providerId, ct).ConfigureAwait(false) is { } newWorkError)
        {
            return newWorkError;
        }

        if (booking.Status == BookingStatus.Confirmed && booking.ScheduledDate == date && booking.TimeSlot == timeSlot)
        {
            return BookingErrors.InvalidProposal;
        }

        var capacity = await schedule.LockCapacityAsync(providerId, ct).ConfigureAwait(false);
        var loads = await schedule.GetSlotLoadAsync(providerId, date, date, bookingId, ct).ConfigureAwait(false);
        if (loads.Where(l => l.Slot == timeSlot).Sum(l => l.Count) >= capacity) return BookingErrors.SlotFull;

        DateTimeOffset? respondBy = null;
        if (booking.Status == BookingStatus.Requested)
        {
            var responseHours = (int)await settings.GetInt64Async(AppSettingKeys.BookingResponseHours, ct).ConfigureAwait(false);
            respondBy = BookingTime.RespondBy(now, responseHours, date, timeSlot);
        }

        await bookings.SubmitTimeProposalAsync(bookingId, currentUser.RequireUserId(), date, timeSlot, clean, respondBy, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.time_proposed", new { bookingId, code = booking.Code, reason = clean }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public Task<Result> DeclineAsync(Guid bookingId, string? reason, CancellationToken ct)
    {
        var clean = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (clean is { Length: > 500 }) return Task.FromResult<Result>(BookingErrors.ReasonRequired);
        return ChangeAsync(bookingId, BookingStatus.Requested, BookingStatus.Declined, "booking.declined", clean,
            (b, now) => bookings.DeclineAsync(b.Id, clean, now, ct), ct);
    }

    /// <summary>
    /// The professional has arrived and starts (or inspects) the work. A business must have a worker the customer
    /// confirmed, and enters the customer's start code; after 5 wrong codes the customer gets a new one.
    /// </summary>
    public async Task<Result> StartAsync(Guid bookingId, string? code, CancellationToken ct)
    {
        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (booking.Status != BookingStatus.Confirmed) return BookingErrors.WrongStatus;

        if (booking.UsesStartCode)
        {
            var workers = await bookings.GetWorkersAsync(bookingId, ct).ConfigureAwait(false);
            if (workers.Count == 0 || workers[^1].Status != BookingWorkers.Confirmed) return BookingErrors.WorkerNotConfirmed;

            if (code?.Trim() != booking.StartCode)
            {
                var replace = booking.StartAttempts + 1 >= BookingWorkers.MaxStartCodeAttempts;
                await bookings.RecordWrongStartCodeAsync(bookingId, replace ? BookingTime.NewCompletionCode() : null, ct).ConfigureAwait(false);
                if (replace)
                {
                    await notifications.AddAsync(booking.CustomerId, "booking.start_code_replaced", new { bookingId, code = booking.Code }, ct)
                        .ConfigureAwait(false);
                }

                await transaction.CommitAsync(ct).ConfigureAwait(false);
                return replace ? BookingErrors.StartCodeReplaced : BookingErrors.WrongStartCode;
            }
        }

        await bookings.StartAsync(bookingId, now, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.InProgress, currentUser.RequireUserId(), null, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.started", new { bookingId, code = booking.Code, reason = (string?)null }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// A business names the worker it will send (name and mobile number). Allowed after accepting and until the work
    /// starts; a worker already named is replaced. The customer confirms or asks for someone else.
    /// </summary>
    public async Task<Result> AssignWorkerAsync(Guid bookingId, string? name, string? phone, CancellationToken ct)
    {
        var cleanName = name?.Trim() ?? "";
        var parsed = PhoneNumber.Parse(phone ?? "");
        if (cleanName.Length is < 2 or > 100 || parsed.IsFailure) return BookingErrors.InvalidWorker;

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (!booking.IsBusiness) return BookingErrors.NotBusiness;
        if (!BookingWorkers.AllowsAssignment(booking.Status)) return BookingErrors.WrongStatus;

        await bookings.AssignWorkerAsync(bookingId, cleanName, parsed.Value.E164, currentUser.RequireUserId(), now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.worker_assigned", new { bookingId, code = booking.Code, worker = cleanName }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Cancels an accepted booking before the work starts. A reason is required; the customer is told.</summary>
    public Task<Result> CancelAsync(Guid bookingId, string? reason, CancellationToken ct)
    {
        var clean = reason?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > 500) return Task.FromResult<Result>(BookingErrors.ReasonRequired);
        return ChangeAsync(bookingId, BookingStatus.Confirmed, BookingStatus.Cancelled, "booking.cancelled_by_provider", clean,
            (b, now) => bookings.CancelAsync(b.Id, "provider", clean, now, ct), ct);
    }

    /// <summary>
    /// Sends a price. Before a price is agreed it is the main price of the work (with an optional expected finish date);
    /// afterwards it is extra work, added to the price once the customer accepts. A waiting quotation is replaced.
    /// </summary>
    public async Task<Result> SendQuotationAsync(Guid bookingId, QuotationInput input, CancellationToken ct)
    {
        var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        var today = BookingTime.TodayInIndia(clock.UtcNow);
        if (input.AmountPaise is < 100 or > MaxQuotationPaise || notes is { Length: > 1000 } || !IsWithinYear(input.ExpectedFinishDate, today))
        {
            return BookingErrors.InvalidQuotation;
        }

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (!BookingStatus.AllowsQuotation(booking.Status)) return BookingErrors.WrongStatus;

        var kind = QuotationKinds.For(booking.AgreedAmountPaise);
        if (kind == QuotationKinds.Extra && booking.Status != BookingStatus.InProgress) return BookingErrors.ExtraNeedsWork;
        var clean = input with { Notes = notes, ExpectedFinishDate = kind == QuotationKinds.Main ? input.ExpectedFinishDate : null };

        await bookings.SubmitQuotationAsync(bookingId, providerId, kind, clean, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.quotation_sent", new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Finishes the work with the code the customer reads out. The price must be agreed, except when the booking has a
    /// visit charge: then it can end with the visit only. After 5 wrong codes the customer gets a new code.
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

        var charges = BookingPricing.Settle(booking.VisitFeePaise, booking.VisitFeeWaivedAbovePaise, booking.AgreedAmountPaise);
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

        // A welcome offer on the booking is worked out on the final total; the platform pays the discount.
        var offer = await bookings.GetBookingOfferAsync(bookingId, ct).ConfigureAwait(false);
        var discount = offer?.DiscountOn(charges.TotalPaise);
        await bookings.CompleteAsync(bookingId, providerId, charges.VisitChargePaise, charges.TotalPaise, discount, now, ct).ConfigureAwait(false);

        // Referral booking credit the customer already has pays what is left; then a pending customer referral
        // qualifies on this first completed booking (its credit is used from the next booking on).
        var credit = await referrals.UseBookingCreditAsync(booking.CustomerId, bookingId, charges.TotalPaise - (discount ?? 0), now, ct)
            .ConfigureAwait(false);
        if (credit > 0) await bookings.SetCreditAsync(bookingId, credit, ct).ConfigureAwait(false);

        // The platform's commission on the work, and the discounts it funds credited to the professional.
        await commission.ChargeAsync(bookingId, providerId, booking.ProviderAccountType, charges.TotalPaise, charges.VisitChargePaise,
            discount ?? 0, credit, now, ct).ConfigureAwait(false);
        await referrals.QualifyAsync(booking.CustomerId, ReferralParties.Customer, currentUser.RequireUserId(), now, ct).ConfigureAwait(false);
        await bookings.AddEventAsync(bookingId, booking.Status, BookingStatus.Completed, currentUser.RequireUserId(), null, now, ct)
            .ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.completed", new { bookingId, code = booking.Code, discountPaise = discount ?? 0, creditPaise = credit }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// A work update for the customer: what was done, optionally the next visit date and up to 3 photos. Allowed once
    /// accepted and until the work is finished.
    /// </summary>
    public async Task<Result> PostUpdateAsync(Guid bookingId, string? note, DateOnly? nextVisitDate,
        IReadOnlyList<(Stream Content, long Length)> photos, CancellationToken ct)
    {
        var clean = note?.Trim();
        var today = BookingTime.TodayInIndia(clock.UtcNow);
        if (string.IsNullOrEmpty(clean) || clean.Length > 1000 || !IsWithinYear(nextVisitDate, today)
            || photos.Count > BookingProgress.MaxPhotosPerUpdate)
        {
            return BookingErrors.InvalidUpdate;
        }

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        // Read and check the photos before anything is written.
        var checkedPhotos = new List<(MemoryStream Buffer, string ContentType)>();
        try
        {
            foreach (var (content, length) in photos)
            {
                var photo = await ReadPhotoAsync(content, length, ct).ConfigureAwait(false);
                if (photo is null) return BookingErrors.InvalidUpdate;
                checkedPhotos.Add(photo.Value);
            }

            return await AddUpdateAsync(bookingId, providerId, "progress", clean, nextVisitDate, null, checkedPhotos, "booking.update_posted", ct)
                .ConfigureAwait(false);
        }
        finally
        {
            foreach (var (buffer, _) in checkedPhotos) await buffer.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Changes the expected finish date, with a reason the customer sees.</summary>
    public async Task<Result> ChangeFinishDateAsync(Guid bookingId, DateOnly date, string? reason, CancellationToken ct)
    {
        var clean = reason?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > 1000) return BookingErrors.ReasonRequired;
        if (!IsWithinYear(date, BookingTime.TodayInIndia(clock.UtcNow))) return BookingErrors.InvalidUpdate;

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;
        return await AddUpdateAsync(bookingId, providerId, "finish_date", clean, null, date, [], "booking.finish_date_changed", ct)
            .ConfigureAwait(false);
    }

    /// <summary>Records money the customer paid (advance, instalment or final). The customer confirms or disputes it.</summary>
    public async Task<Result> RecordPaymentAsync(Guid bookingId, PaymentInput input, CancellationToken ct)
    {
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (input.AmountPaise is < 100 or > MaxQuotationPaise || input.Method is null || !PaymentMethods.All.Contains(input.Method)
            || note is { Length: > 300 })
        {
            return BookingErrors.InvalidPayment;
        }

        var (providerId, error) = await OwnProviderAsync(ct).ConfigureAwait(false);
        if (error is not null) return error;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
        if (!BookingProgress.AllowsPayments(booking.Status)) return BookingErrors.WrongStatus;

        var recorded = await bookings.GetPaymentSummaryAsync(bookingId, ct).ConfigureAwait(false);
        if (recorded.Count >= BookingProgress.MaxPayments) return BookingErrors.TooManyPayments;

        // Never more than the customer owes. Before completion that is known once the price is agreed.
        var payable = recorded.FinalPayablePaise
            ?? (booking.AgreedAmountPaise is null
                ? null
                : BookingPricing.Settle(booking.VisitFeePaise, booking.VisitFeeWaivedAbovePaise, booking.AgreedAmountPaise)?.TotalPaise);
        if (payable is { } most && recorded.RecordedPaise + input.AmountPaise > most) return BookingErrors.PaymentTooLarge;


        await bookings.AddPaymentAsync(bookingId, currentUser.RequireUserId(), input with { Note = note }, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(booking.CustomerId, "booking.payment_recorded", new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<Result> AddUpdateAsync(Guid bookingId, Guid providerId, string kind, string note, DateOnly? nextVisitDate,
        DateOnly? newFinishDate, IReadOnlyList<(MemoryStream Buffer, string ContentType)> photos, string notification, CancellationToken ct)
    {
        var saved = new List<UpdatePhoto>();
        try
        {
            var now = clock.UtcNow;
            await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
            var booking = await bookings.LockAsync(bookingId, ct).ConfigureAwait(false);
            if (booking is null || booking.ProviderId != providerId) return BookingErrors.NotFound;
            if (!BookingProgress.AllowsUpdates(booking.Status)) return BookingErrors.WrongStatus;
            if (await bookings.CountUpdatesAsync(bookingId, ct).ConfigureAwait(false) >= BookingProgress.MaxUpdates) return BookingErrors.TooManyUpdates;

            foreach (var (buffer, contentType) in photos)
            {
                buffer.Position = 0;
                saved.Add(new UpdatePhoto(await files.SaveAsync(buffer, "bookings", ct).ConfigureAwait(false), contentType, buffer.Length));
            }

            await bookings.AddUpdateAsync(bookingId, currentUser.RequireUserId(), kind, note, nextVisitDate, newFinishDate, saved, now, ct)
                .ConfigureAwait(false);
            await notifications.AddAsync(booking.CustomerId, notification, new { bookingId, code = booking.Code }, ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            saved.Clear();
            return Result.Success();
        }
        finally
        {
            // Not committed: don't leave orphaned files.
            foreach (var photo in saved) await files.DeleteAsync(photo.StorageKey, CancellationToken.None).ConfigureAwait(false);
        }
    }

    private static async Task<(MemoryStream Buffer, string ContentType)?> ReadPhotoAsync(Stream content, long length, CancellationToken ct)
    {
        if (length is <= 0 or > FileRules.MaxPhotoBytes) return null;
        var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
        var contentType = buffer.Length is 0 or > FileRules.MaxPhotoBytes
            ? null
            : FileRules.DetectContentType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        var stripped = contentType is not null && FileRules.PhotoTypes.Contains(contentType)
            ? ImageMetadata.Strip(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), contentType) // GPS location, camera
            : null;
        await buffer.DisposeAsync().ConfigureAwait(false);
        return stripped is null ? null : (new MemoryStream(stripped, writable: false), contentType!);
    }

    private static bool IsWithinYear(DateOnly? date, DateOnly today) =>
        date is null || (date >= today && date <= today.AddDays(BookingProgress.MaxDaysAhead));

    private async Task<(Guid ProviderId, Error? Error)> OwnProviderAsync(CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        return providerId is null ? (Guid.Empty, ProviderErrors.NotStarted) : (providerId.Value, null);
    }

    /// <summary>
    /// Why the professional cannot take new work: suspended, or blocked for an overdue platform fee. Work they already
    /// accepted is not affected.
    /// </summary>
    private async Task<Error?> NewWorkErrorAsync(Guid providerId, CancellationToken ct)
    {
        var profile = await providers.GetProfileAsync(providerId, ct).ConfigureAwait(false);
        if (profile?.Status != "approved") return ProviderErrors.Suspended;
        return await commissionLedger.IsBlockedAsync(providerId, ct).ConfigureAwait(false) ? CommissionErrors.Blocked : null;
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
