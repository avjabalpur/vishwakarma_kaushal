using Dapper;
using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Infrastructure.Catalog;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Bookings;

public sealed class BookingRepository(DbSession session) : IBookingRepository
{
    private const string ActiveStatuses = "('requested', 'confirmed', 'in_progress')";

    public async Task<BookableService?> GetBookableServiceAsync(Guid providerServiceId, Guid cityId, CancellationToken ct) =>
        // Same rules as search: a live city the service is offered in, an approved and available professional whose
        // travel distance reaches the city centre, an active user and an active service (and trade).
        (await QueryAsync<BookableServiceRow>($"""
            SELECT p.id AS ProviderId, p.user_id AS ProviderUserId, s.id AS CategoryId, ps.pricing_type AS PricingType,
                   ps.price_min_paise AS PriceMinPaise, ps.price_max_paise AS PriceMaxPaise, ps.unit AS Unit,
                   ps.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise
            FROM provider_services ps
            JOIN providers p ON p.id = ps.provider_id
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            JOIN categories s ON s.id = ps.category_id AND s.is_active
            JOIN regions r ON r.id = @CityId AND r.kind = 'city' AND r.operating_status = 'live' AND r.center IS NOT NULL
            WHERE ps.id = @Id AND ps.is_active
              AND p.status = 'approved' AND p.is_available AND p.deleted_at IS NULL
              AND NOT EXISTS (SELECT 1 FROM categories t WHERE t.id = s.parent_id AND NOT t.is_active)
              AND ST_DWithin(p.base_location, r.center, p.service_radius_km * 1000)
              AND {CatalogSql.ServiceOfferedIn("s", "r")}
            """, new { Id = providerServiceId, CityId = cityId }, ct).ConfigureAwait(false))
        .Select(r => new BookableService(r.ProviderId, r.ProviderUserId, r.CategoryId, r.PricingType, r.PriceMinPaise, r.PriceMaxPaise, r.Unit,
            r.VisitFeeWaivedAbovePaise)).FirstOrDefault();

    public async Task<Guid?> GetAddressCityAsync(Guid addressId, Guid customerId, CancellationToken ct) =>
        (await QueryAsync<Guid?>("""
            SELECT a.region_id FROM addresses a
            JOIN regions r ON r.id = a.region_id AND r.kind = 'city' AND r.operating_status = 'live'
            WHERE a.id = @Id AND a.user_id = @UserId AND a.deleted_at IS NULL
            """, new { Id = addressId, UserId = customerId }, ct).ConfigureAwait(false)).FirstOrDefault();

    public async Task<int> CountOpenRequestsAsync(Guid customerId, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT count(*)::int FROM bookings WHERE customer_id = @Id AND status = 'requested'",
            new { Id = customerId }, ct).ConfigureAwait(false))[0];

    public Task CreateAsync(NewBooking booking, CancellationToken ct) =>
        // The address is copied, so editing or removing the saved address never changes the booking.
        ExecuteAsync("""
            INSERT INTO bookings (id, code, customer_id, provider_id, category_id, provider_service_id, address_id, region_id,
                                  address_line, locality, city, pincode, location, scheduled_date, time_slot, customer_note,
                                  pricing_type, price_min_paise, price_max_paise, unit, visit_fee_paise, visit_fee_waived_above_paise,
                                  agreed_amount_paise, status, created_at, updated_at)
            SELECT @Id, @Code, @CustomerId, @ProviderId, @CategoryId, @ProviderServiceId, a.id, a.region_id,
                   concat_ws(', ', a.line1, a.line2, a.landmark), a.locality, a.city, a.pincode, a.location, @Date::date, @TimeSlot, @Note,
                   @PricingType, @PriceMin, @PriceMax, @Unit, @VisitFee, @Waiver,
                   @Agreed, 'requested', @Now, @Now
            FROM addresses a WHERE a.id = @AddressId
            """, new
        {
            booking.Id,
            booking.Code,
            booking.CustomerId,
            booking.Service.ProviderId,
            booking.Service.CategoryId,
            booking.ProviderServiceId,
            booking.AddressId,
            Date = booking.ScheduledDate.ToDateTime(TimeOnly.MinValue),
            booking.TimeSlot,
            booking.Note,
            booking.Service.PricingType,
            PriceMin = booking.Service.PriceMinPaise,
            PriceMax = booking.Service.PriceMaxPaise,
            booking.Service.Unit,
            VisitFee = booking.VisitFeePaise,
            Waiver = booking.VisitFeePaise is null ? null : booking.Service.VisitFeeWaivedAbovePaise,
            Agreed = booking.AgreedAmountPaise,
            booking.Now,
        }, ct);

    public async Task<BookingState?> LockAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<StateRow>("""
            SELECT b.id AS Id, b.code AS Code, b.status AS Status, b.customer_id AS CustomerId, b.provider_id AS ProviderId,
                   p.user_id AS ProviderUserId, b.pricing_type AS PricingType, b.visit_fee_paise AS VisitFeePaise,
                   b.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise, b.agreed_amount_paise AS AgreedAmountPaise,
                   b.completion_code AS CompletionCode, b.completion_attempts AS CompletionAttempts
            FROM bookings b JOIN providers p ON p.id = b.provider_id
            WHERE b.id = @Id
            FOR UPDATE OF b
            """, new { Id = bookingId }, ct).ConfigureAwait(false))
        .Select(r => new BookingState(r.Id, r.Code, r.Status, r.CustomerId, r.ProviderId, r.ProviderUserId, r.PricingType, r.VisitFeePaise,
            r.VisitFeeWaivedAbovePaise, r.AgreedAmountPaise, r.CompletionCode, r.CompletionAttempts)).FirstOrDefault();

    public Task AddEventAsync(Guid bookingId, string? fromStatus, string toStatus, Guid actorId, string? note, DateTimeOffset now,
        CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO booking_events (id, booking_id, from_status, to_status, actor_user_id, note, created_at)
            VALUES (@Id, @BookingId, @From, @To, @Actor, @Note, @Now)
            """, new { Id = Guid.CreateVersion7(now), BookingId = bookingId, From = fromStatus, To = toStatus, Actor = actorId, Note = note, Now = now },
            ct);

    public Task ConfirmAsync(Guid bookingId, string completionCode, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE bookings SET status = 'confirmed', confirmed_at = @Now, completion_code = @Code, completion_attempts = 0,
                   version = version + 1, updated_at = @Now
            WHERE id = @Id
            """, new { Id = bookingId, Code = completionCode, Now = now }, ct);

    public Task DeclineAsync(Guid bookingId, string? reason, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE bookings SET status = 'declined', declined_at = @Now, cancellation_reason = @Reason, version = version + 1, updated_at = @Now
            WHERE id = @Id
            """, new { Id = bookingId, Reason = reason, Now = now }, ct);

    public Task CancelAsync(Guid bookingId, string cancelledBy, string reason, DateTimeOffset now, CancellationToken ct) =>
        // A waiting quotation is withdrawn with the booking.
        ExecuteAsync("""
            UPDATE bookings SET status = 'cancelled', cancelled_by = @By, cancellation_reason = @Reason, cancelled_at = @Now,
                   completion_code = NULL, version = version + 1, updated_at = @Now
            WHERE id = @Id;
            UPDATE quotations SET status = 'withdrawn', updated_at = @Now WHERE booking_id = @Id AND status = 'submitted';
            """, new { Id = bookingId, By = cancelledBy, Reason = reason, Now = now }, ct);

    public Task StartAsync(Guid bookingId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("UPDATE bookings SET status = 'in_progress', started_at = @Now, version = version + 1, updated_at = @Now WHERE id = @Id",
            new { Id = bookingId, Now = now }, ct);

    public Task CompleteAsync(Guid bookingId, Guid providerId, long visitChargePaise, long totalPaise, DateTimeOffset now, CancellationToken ct) =>
        // A quotation still waiting is withdrawn: the work finished without it (visit only).
        ExecuteAsync("""
            UPDATE bookings SET status = 'completed', completed_at = @Now, visit_charge_paise = @Visit, total_paise = @Total,
                   completion_code = NULL, version = version + 1, updated_at = @Now
            WHERE id = @Id;
            UPDATE quotations SET status = 'withdrawn', updated_at = @Now WHERE booking_id = @Id AND status = 'submitted';
            UPDATE providers SET completed_jobs_count = completed_jobs_count + 1 WHERE id = @ProviderId;
            """, new { Id = bookingId, ProviderId = providerId, Visit = visitChargePaise, Total = totalPaise, Now = now }, ct);

    public Task RecordWrongCodeAsync(Guid bookingId, string? newCode, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE bookings
            SET completion_attempts = CASE WHEN @NewCode IS NULL THEN completion_attempts + 1 ELSE 0 END,
                completion_code = COALESCE(@NewCode, completion_code)
            WHERE id = @Id
            """, new { Id = bookingId, NewCode = newCode }, ct);

    public async Task<BookingQuotation?> GetLiveQuotationAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<QuotationRow>("""
            SELECT id AS Id, amount_paise AS AmountPaise, includes_material AS IncludesMaterial, notes AS Notes, status AS Status,
                   created_at AS CreatedAt
            FROM quotations WHERE booking_id = @Id AND status IN ('submitted', 'accepted')
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).FirstOrDefault();

    public Task SubmitQuotationAsync(Guid bookingId, Guid providerId, QuotationInput input, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE quotations SET status = 'withdrawn', updated_at = @Now WHERE booking_id = @BookingId AND status = 'submitted';
            INSERT INTO quotations (id, booking_id, provider_id, quote_type, amount_paise, includes_material, notes, status, created_at, updated_at)
            VALUES (@Id, @BookingId, @ProviderId, 'final', @Amount, @Material, @Notes, 'submitted', @Now, @Now);
            """, new
        {
            Id = Guid.CreateVersion7(now),
            BookingId = bookingId,
            ProviderId = providerId,
            Amount = input.AmountPaise,
            Material = input.IncludesMaterial,
            input.Notes,
            Now = now,
        }, ct);

    public Task RespondToQuotationAsync(Guid bookingId, Guid quotationId, bool accept, long amountPaise, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE quotations SET status = @Status, responded_at = @Now, updated_at = @Now WHERE id = @QuotationId;
            UPDATE bookings SET agreed_amount_paise = @Amount, version = version + 1, updated_at = @Now WHERE id = @BookingId AND @Accept;
            """, new { BookingId = bookingId, QuotationId = quotationId, Status = accept ? "accepted" : "declined", Accept = accept, Amount = amountPaise, Now = now },
            ct);

    public async Task<int> CountPhotosAsync(Guid bookingId, string kind, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT count(*)::int FROM booking_photos WHERE booking_id = @Id AND kind = @Kind",
            new { Id = bookingId, Kind = kind }, ct).ConfigureAwait(false))[0];

    public Task AddPhotoAsync(Guid bookingId, Guid userId, string kind, string storageKey, string contentType, long sizeBytes, DateTimeOffset now,
        CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO files (id, owner_user_id, purpose, storage_key, content_type, size_bytes, status, uploaded_at)
            VALUES (@FileId, @UserId, 'booking_photo', @Key, @ContentType, @Size, 'uploaded', @Now);
            INSERT INTO booking_photos (booking_id, file_id, kind, created_at) VALUES (@BookingId, @FileId, @Kind, @Now);
            """, new
        {
            FileId = Guid.CreateVersion7(now),
            BookingId = bookingId,
            UserId = userId,
            Kind = kind,
            Key = storageKey,
            ContentType = contentType,
            Size = sizeBytes,
            Now = now,
        }, ct);

    public async Task<(string StorageKey, string ContentType, Guid CustomerId, Guid ProviderUserId)?> GetPhotoAsync(Guid bookingId, Guid fileId,
        CancellationToken ct)
    {
        var rows = await QueryAsync<PhotoRow>("""
            SELECT f.storage_key AS StorageKey, f.content_type AS ContentType, b.customer_id AS CustomerId, p.user_id AS ProviderUserId
            FROM booking_photos bp
            JOIN files f ON f.id = bp.file_id AND f.status = 'uploaded'
            JOIN bookings b ON b.id = bp.booking_id
            JOIN providers p ON p.id = b.provider_id
            WHERE bp.booking_id = @BookingId AND bp.file_id = @FileId
            """, new { BookingId = bookingId, FileId = fileId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].StorageKey, rows[0].ContentType, rows[0].CustomerId, rows[0].ProviderUserId);
    }

    public async Task<(BookingDetail Detail, Guid CustomerId, Guid ProviderUserId)?> GetDetailAsync(Guid bookingId, CancellationToken ct)
    {
        var rows = await QueryAsync<DetailRow>("""
            SELECT b.id AS Id, b.code AS Code, b.status AS Status, b.customer_id AS CustomerId, p.user_id AS ProviderUserId,
                   p.id AS ProviderId, pu.display_name AS ProviderName, p.business_name AS ProviderBusinessName,
                   p.profile_photo_file_id AS ProviderPhotoId, p.pm_vishwakarma_verified_at IS NOT NULL AS ProviderPmVishwakarma,
                   pu.phone_e164 AS ProviderPhone, cu.display_name AS CustomerName, cu.phone_e164 AS CustomerPhone,
                   b.category_id AS ServiceId, COALESCE(en.name, c.slug) AS ServiceNameEn, COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi,
                   b.pricing_type AS PricingType, b.price_min_paise AS PriceMinPaise, b.price_max_paise AS PriceMaxPaise, b.unit AS Unit,
                   b.visit_fee_paise AS VisitFeePaise, b.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise,
                   b.address_line AS AddressLine, b.locality AS Locality, b.city AS City, b.pincode AS Pincode,
                   b.scheduled_date AS ScheduledDate, b.time_slot AS TimeSlot, b.customer_note AS CustomerNote,
                   b.agreed_amount_paise AS AgreedAmountPaise, b.visit_charge_paise AS VisitChargePaise, b.total_paise AS TotalPaise,
                   b.completion_code AS CompletionCode, b.cancelled_by AS CancelledBy, b.cancellation_reason AS Reason,
                   b.created_at AS CreatedAt, b.confirmed_at AS ConfirmedAt, b.started_at AS StartedAt, b.completed_at AS CompletedAt
            FROM bookings b
            JOIN providers p ON p.id = b.provider_id
            JOIN users pu ON pu.id = p.user_id
            JOIN users cu ON cu.id = b.customer_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE b.id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;

        // The latest quotation the customer has seen an answer to, or is answering (withdrawn revisions are history).
        var quotation = (await QueryAsync<QuotationRow>("""
            SELECT id AS Id, amount_paise AS AmountPaise, includes_material AS IncludesMaterial, notes AS Notes, status AS Status,
                   created_at AS CreatedAt
            FROM quotations WHERE booking_id = @Id AND status IN ('submitted', 'accepted', 'declined')
            ORDER BY created_at DESC LIMIT 1
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(q => q.ToModel()).FirstOrDefault();

        var photos = (await QueryAsync<PhotoListRow>("""
            SELECT bp.file_id AS FileId, bp.kind AS Kind FROM booking_photos bp
            JOIN files f ON f.id = bp.file_id AND f.status = 'uploaded'
            WHERE bp.booking_id = @Id ORDER BY bp.created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(p => new BookingPhoto(p.FileId, p.Kind)).ToList();

        var r = rows[0];
        var detail = new BookingDetail(r.Id, r.Code, r.Status, "", r.ProviderId, r.ProviderName, r.ProviderBusinessName, r.ProviderPhotoId,
            r.ProviderPmVishwakarma, r.ProviderPhone, r.CustomerName, r.CustomerPhone, r.ServiceId, r.ServiceNameEn, r.ServiceNameHi, r.PricingType,
            r.PriceMinPaise, r.PriceMaxPaise, r.Unit, r.VisitFeePaise, r.VisitFeeWaivedAbovePaise, r.AddressLine, r.Locality, r.City, r.Pincode,
            DateOnly.FromDateTime(r.ScheduledDate), r.TimeSlot, r.CustomerNote, r.AgreedAmountPaise, r.VisitChargePaise, r.TotalPaise,
            r.CompletionCode, r.CancelledBy, r.Reason, DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.ConfirmedAt), DbTime.ToOffset(r.StartedAt),
            DbTime.ToOffset(r.CompletedAt), quotation, photos);
        return (detail, r.CustomerId, r.ProviderUserId);
    }

    public Task<PagedResult<BookingListItem>> ListForCustomerAsync(Guid customerId, bool active, PageRequest page, CancellationToken ct) =>
        ListAsync("b.customer_id = @OwnerId", "pu.display_name", customerId, active, page, ct);

    public Task<PagedResult<BookingListItem>> ListForProviderAsync(Guid providerId, bool active, PageRequest page, CancellationToken ct) =>
        ListAsync("b.provider_id = @OwnerId", "cu.display_name", providerId, active, page, ct);

    // ownerFilter and counterpart are fixed SQL fragments from this class, never user input.
    private async Task<PagedResult<BookingListItem>> ListAsync(string ownerFilter, string counterpart, Guid ownerId, bool active, PageRequest page,
        CancellationToken ct)
    {
        var statusFilter = active ? $"b.status IN {ActiveStatuses}" : $"b.status NOT IN {ActiveStatuses}";
        var order = active ? "b.scheduled_date, b.created_at" : "b.created_at DESC";
        var rows = await QueryAsync<ListRow>($"""
            SELECT b.id AS Id, b.code AS Code, b.status AS Status, COALESCE(en.name, c.slug) AS ServiceNameEn,
                   COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi, {counterpart} AS CounterpartName,
                   b.scheduled_date AS ScheduledDate, b.time_slot AS TimeSlot, b.city AS City, b.locality AS Locality,
                   EXISTS (SELECT 1 FROM quotations q WHERE q.booking_id = b.id AND q.status = 'submitted') AS QuotationWaiting,
                   b.total_paise AS TotalPaise, b.created_at AS CreatedAt, count(*) OVER () AS Total
            FROM bookings b
            JOIN providers p ON p.id = b.provider_id
            JOIN users pu ON pu.id = p.user_id
            JOIN users cu ON cu.id = b.customer_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE {ownerFilter} AND {statusFilter}
            ORDER BY {order}
            OFFSET @Skip LIMIT @Take
            """, new { OwnerId = ownerId, page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new BookingListItem(r.Id, r.Code, r.Status, r.ServiceNameEn, r.ServiceNameHi, r.CounterpartName,
            DateOnly.FromDateTime(r.ScheduledDate), r.TimeSlot, r.City, r.Locality, r.QuotationWaiting, r.TotalPaise, DbTime.ToOffset(r.CreatedAt))).ToList();
        return new PagedResult<BookingListItem>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    private sealed record BookableServiceRow(Guid ProviderId, Guid ProviderUserId, Guid CategoryId, string PricingType, long? PriceMinPaise,
        long? PriceMaxPaise, string? Unit, long? VisitFeeWaivedAbovePaise);

    private sealed record StateRow(Guid Id, string Code, string Status, Guid CustomerId, Guid ProviderId, Guid ProviderUserId, string PricingType,
        long? VisitFeePaise, long? VisitFeeWaivedAbovePaise, long? AgreedAmountPaise, string? CompletionCode, int CompletionAttempts);

    private sealed record PhotoRow(string StorageKey, string ContentType, Guid CustomerId, Guid ProviderUserId);

    private sealed record PhotoListRow(Guid FileId, string Kind);

    private sealed class QuotationRow
    {
        public Guid Id { get; set; }
        public long AmountPaise { get; set; }
        public bool IncludesMaterial { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }

        public BookingQuotation ToModel() => new(Id, AmountPaise, IncludesMaterial, Notes, Status, DbTime.ToOffset(CreatedAt));
    }

    private sealed class ListRow
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Status { get; set; } = "";
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public string? CounterpartName { get; set; }
        public DateTime ScheduledDate { get; set; }
        public string TimeSlot { get; set; } = "";
        public string City { get; set; } = "";
        public string? Locality { get; set; }
        public bool QuotationWaiting { get; set; }
        public long? TotalPaise { get; set; }
        public DateTime CreatedAt { get; set; }
        public long Total { get; set; }
    }

    private sealed class DetailRow
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Status { get; set; } = "";
        public Guid CustomerId { get; set; }
        public Guid ProviderUserId { get; set; }
        public Guid ProviderId { get; set; }
        public string? ProviderName { get; set; }
        public string? ProviderBusinessName { get; set; }
        public Guid? ProviderPhotoId { get; set; }
        public bool ProviderPmVishwakarma { get; set; }
        public string? ProviderPhone { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public Guid ServiceId { get; set; }
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public string PricingType { get; set; } = "";
        public long? PriceMinPaise { get; set; }
        public long? PriceMaxPaise { get; set; }
        public string? Unit { get; set; }
        public long? VisitFeePaise { get; set; }
        public long? VisitFeeWaivedAbovePaise { get; set; }
        public string? AddressLine { get; set; }
        public string? Locality { get; set; }
        public string City { get; set; } = "";
        public string? Pincode { get; set; }
        public DateTime ScheduledDate { get; set; }
        public string TimeSlot { get; set; } = "";
        public string? CustomerNote { get; set; }
        public long? AgreedAmountPaise { get; set; }
        public long? VisitChargePaise { get; set; }
        public long? TotalPaise { get; set; }
        public string? CompletionCode { get; set; }
        public string? CancelledBy { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
