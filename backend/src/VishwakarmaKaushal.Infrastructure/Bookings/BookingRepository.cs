using Dapper;
using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Infrastructure.Catalog;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Bookings;

public sealed class BookingRepository(DbSession session) : IBookingRepository
{
    private const string ActiveStatuses = "('requested', 'confirmed', 'in_progress')";

    // A suggested time still waiting is withdrawn whenever the booking moves on without it.
    private const string WithdrawTimeProposal =
        "UPDATE booking_time_proposals SET status = 'withdrawn' WHERE booking_id = @Id AND status = 'submitted';";

    private const string StateColumns = """
        b.id AS Id, b.code AS Code, b.status AS Status, b.customer_id AS CustomerId, b.provider_id AS ProviderId,
        p.user_id AS ProviderUserId, b.pricing_type AS PricingType, b.visit_fee_paise AS VisitFeePaise,
        b.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise, b.agreed_amount_paise AS AgreedAmountPaise,
        b.completion_code AS CompletionCode, b.completion_attempts AS CompletionAttempts,
        b.scheduled_date AS ScheduledDate, b.time_slot AS TimeSlot, b.preferred_slots AS PreferredSlots,
        p.account_type AS ProviderAccountType, b.start_code AS StartCode, b.start_attempts AS StartAttempts
        """;

    public async Task<BookableService?> GetBookableServiceAsync(Guid providerServiceId, Guid cityId, CancellationToken ct) =>
        // Same rules as search: a live city the service is offered in, an approved and available professional whose
        // travel distance reaches the city centre, an active user and an active service (and trade).
        (await QueryAsync<BookableServiceRow>($"""
            SELECT p.id AS ProviderId, p.user_id AS ProviderUserId, s.id AS CategoryId, ps.pricing_type AS PricingType,
                   ps.price_min_paise AS PriceMinPaise, ps.price_max_paise AS PriceMaxPaise, ps.unit AS Unit,
                   p.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise, p.visit_fee_paise AS VisitFeePaise
            FROM provider_services ps
            JOIN providers p ON p.id = ps.provider_id
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            JOIN categories s ON s.id = ps.category_id AND s.is_active
            JOIN regions r ON r.id = @CityId AND r.kind = 'city' AND r.operating_status = 'live' AND r.center IS NOT NULL
            WHERE ps.id = @Id AND ps.is_active
              AND p.status = 'approved' AND p.is_available AND p.deleted_at IS NULL AND p.commission_blocked_at IS NULL
              AND NOT EXISTS (SELECT 1 FROM categories t WHERE t.id = s.parent_id AND NOT t.is_active)
              AND ST_DWithin(p.base_location, r.center, p.service_radius_km * 1000)
              AND {CatalogSql.ServiceOfferedIn("s", "r")}
            """, new { Id = providerServiceId, CityId = cityId }, ct).ConfigureAwait(false))
        .Select(r => new BookableService(r.ProviderId, r.ProviderUserId, r.CategoryId, r.PricingType, r.PriceMinPaise, r.PriceMaxPaise, r.Unit,
            r.VisitFeeWaivedAbovePaise, r.VisitFeePaise)).FirstOrDefault();

    public async Task<Guid?> GetAddressCityAsync(Guid addressId, Guid customerId, CancellationToken ct) =>
        (await QueryAsync<Guid?>("""
            SELECT a.region_id FROM addresses a
            JOIN regions r ON r.id = a.region_id AND r.kind = 'city' AND r.operating_status = 'live'
            WHERE a.id = @Id AND a.user_id = @UserId AND a.deleted_at IS NULL
            """, new { Id = addressId, UserId = customerId }, ct).ConfigureAwait(false)).FirstOrDefault();

    public async Task<bool> LockCustomerAsync(Guid customerId, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT onboarded_at IS NOT NULL FROM users WHERE id = @Id FOR NO KEY UPDATE",
            new { Id = customerId }, ct).ConfigureAwait(false)).FirstOrDefault();

    public async Task<bool> HasSameRequestAsync(Guid customerId, Guid providerServiceId, Guid addressId, DateOnly date,
        IReadOnlyList<string> slots, CancellationToken ct) =>
        (await QueryAsync<bool>("""
            SELECT EXISTS (
              SELECT 1 FROM bookings
              WHERE customer_id = @CustomerId AND status = 'requested' AND provider_service_id = @ServiceId AND address_id = @AddressId
                AND scheduled_date = @Date::date AND preferred_slots::text[] && @Slots::text[])
            """, new
        {
            CustomerId = customerId,
            ServiceId = providerServiceId,
            AddressId = addressId,
            Date = date.ToDateTime(TimeOnly.MinValue),
            Slots = slots.ToArray(),
        }, ct).ConfigureAwait(false))[0];

    public async Task<int> CountOpenRequestsAsync(Guid customerId, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT count(*)::int FROM bookings WHERE customer_id = @Id AND status = 'requested'",
            new { Id = customerId }, ct).ConfigureAwait(false))[0];

    public Task CreateAsync(NewBooking booking, CancellationToken ct) =>
        // The address is copied, so editing or removing the saved address never changes the booking.
        ExecuteAsync("""
            INSERT INTO bookings (id, code, customer_id, provider_id, category_id, provider_service_id, address_id, region_id,
                                  address_line, locality, city, pincode, location, scheduled_date, preferred_slots, respond_by, customer_note,
                                  pricing_type, price_min_paise, price_max_paise, unit, visit_fee_paise, visit_fee_waived_above_paise,
                                  agreed_amount_paise, offer_id, status, created_at, updated_at)
            SELECT @Id, @Code, @CustomerId, @ProviderId, @CategoryId, @ProviderServiceId, a.id, a.region_id,
                   concat_ws(', ', a.line1, a.line2, a.landmark), a.locality, a.city, a.pincode, a.location, @Date::date, @Slots,
                   @RespondBy, @Note,
                   @PricingType, @PriceMin, @PriceMax, @Unit, @VisitFee, @Waiver,
                   @Agreed, @OfferId, 'requested', @Now, @Now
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
            Slots = booking.PreferredSlots.ToArray(),
            booking.RespondBy,
            booking.Note,
            booking.Service.PricingType,
            PriceMin = booking.Service.PriceMinPaise,
            PriceMax = booking.Service.PriceMaxPaise,
            booking.Service.Unit,
            VisitFee = booking.VisitFeePaise,
            Waiver = booking.VisitFeePaise is null ? null : booking.Service.VisitFeeWaivedAbovePaise,
            Agreed = booking.AgreedAmountPaise,
            booking.OfferId,
            booking.Now,
        }, ct);

    public async Task<BookingState?> LockAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<StateRow>($"""
            SELECT {StateColumns}
            FROM bookings b JOIN providers p ON p.id = b.provider_id
            WHERE b.id = @Id
            FOR UPDATE OF b
            """, new { Id = bookingId }, ct).ConfigureAwait(false))
        .Select(r => r.ToModel()).FirstOrDefault();

    public async Task<IReadOnlyList<BookingState>> LockDueForExpiryAsync(DateTimeOffset now, int limit, CancellationToken ct) =>
        (await QueryAsync<StateRow>($"""
            SELECT {StateColumns}
            FROM bookings b JOIN providers p ON p.id = b.provider_id
            WHERE b.status = 'requested' AND b.respond_by <= @Now
            ORDER BY b.respond_by
            LIMIT @Limit
            FOR UPDATE OF b SKIP LOCKED
            """, new { Now = now, Limit = limit }, ct).ConfigureAwait(false))
        .Select(r => r.ToModel()).ToList();

    public Task ExpireAsync(Guid bookingId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync($"""
            UPDATE bookings SET status = 'expired', expired_at = @Now, version = version + 1, updated_at = @Now WHERE id = @Id;
            {WithdrawTimeProposal}
            """, new { Id = bookingId, Now = now }, ct);

    public Task AddEventAsync(Guid bookingId, string? fromStatus, string toStatus, Guid? actorId, string? note, DateTimeOffset now,
        CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO booking_events (id, booking_id, from_status, to_status, actor_user_id, note, created_at)
            VALUES (@Id, @BookingId, @From, @To, @Actor, @Note, @Now)
            """, new { Id = Guid.CreateVersion7(now), BookingId = bookingId, From = fromStatus, To = toStatus, Actor = actorId, Note = note, Now = now },
            ct);

    public Task ConfirmAsync(Guid bookingId, DateOnly date, string slot, string completionCode, string? startCode, DateTimeOffset now,
        CancellationToken ct) =>
        ExecuteAsync($"""
            UPDATE bookings SET status = 'confirmed', confirmed_at = @Now, scheduled_date = @Date::date, time_slot = @Slot,
                   completion_code = @Code, completion_attempts = 0, start_code = @StartCode, start_attempts = 0,
                   version = version + 1, updated_at = @Now
            WHERE id = @Id;
            {WithdrawTimeProposal}
            """, new { Id = bookingId, Date = date.ToDateTime(TimeOnly.MinValue), Slot = slot, Code = completionCode, StartCode = startCode, Now = now },
            ct);

    public Task RescheduleAsync(Guid bookingId, DateOnly date, string slot, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE bookings SET scheduled_date = @Date::date, time_slot = @Slot, version = version + 1, updated_at = @Now WHERE id = @Id
            """, new { Id = bookingId, Date = date.ToDateTime(TimeOnly.MinValue), Slot = slot, Now = now }, ct);

    public Task DeclineAsync(Guid bookingId, string? reason, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync($"""
            UPDATE bookings SET status = 'declined', declined_at = @Now, cancellation_reason = @Reason, version = version + 1, updated_at = @Now
            WHERE id = @Id;
            {WithdrawTimeProposal}
            """, new { Id = bookingId, Reason = reason, Now = now }, ct);

    public Task CancelAsync(Guid bookingId, string cancelledBy, string reason, DateTimeOffset now, CancellationToken ct) =>
        // A waiting quotation (and suggested time) is withdrawn with the booking.
        ExecuteAsync($"""
            UPDATE bookings SET status = 'cancelled', cancelled_by = @By, cancellation_reason = @Reason, cancelled_at = @Now,
                   completion_code = NULL, start_code = NULL, version = version + 1, updated_at = @Now
            WHERE id = @Id;
            UPDATE quotations SET status = 'withdrawn', updated_at = @Now WHERE booking_id = @Id AND status = 'submitted';
            {WithdrawTimeProposal}
            """, new { Id = bookingId, By = cancelledBy, Reason = reason, Now = now }, ct);

    public Task StartAsync(Guid bookingId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync($"""
            UPDATE bookings SET status = 'in_progress', started_at = @Now, start_code = NULL, version = version + 1, updated_at = @Now
            WHERE id = @Id;
            {WithdrawTimeProposal}
            """, new { Id = bookingId, Now = now }, ct);

    public Task RecordWrongStartCodeAsync(Guid bookingId, string? newCode, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE bookings SET start_attempts = CASE WHEN @NewCode IS NULL THEN start_attempts + 1 ELSE 0 END,
                   start_code = COALESCE(@NewCode, start_code)
            WHERE id = @Id
            """, new { Id = bookingId, NewCode = newCode }, ct);

    public async Task<IReadOnlyList<BookingWorker>> GetWorkersAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<WorkerRow>("""
            SELECT id AS Id, worker_name AS Name, worker_phone_e164 AS Phone, status AS Status, customer_note AS CustomerNote,
                   created_at AS CreatedAt, responded_at AS RespondedAt
            FROM booking_workers WHERE booking_id = @Id ORDER BY created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false))
        .Select(w => new BookingWorker(w.Id, w.Name, w.Phone, w.Status, w.CustomerNote, DbTime.ToOffset(w.CreatedAt), DbTime.ToOffset(w.RespondedAt)))
        .ToList();

    public Task AssignWorkerAsync(Guid bookingId, string name, string phoneE164, Guid assignedBy, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE booking_workers SET status = 'replaced' WHERE booking_id = @Id AND status IN ('pending', 'confirmed');
            INSERT INTO booking_workers (id, booking_id, worker_name, worker_phone_e164, status, assigned_by, created_at)
            VALUES (@WorkerId, @Id, @Name, @Phone, 'pending', @By, @Now);
            UPDATE bookings SET version = version + 1, updated_at = @Now WHERE id = @Id;
            """, new { WorkerId = Guid.CreateVersion7(now), Id = bookingId, Name = name, Phone = phoneE164, By = assignedBy, Now = now }, ct);

    public Task RespondToWorkerAsync(Guid workerId, bool confirm, string? note, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE booking_workers SET status = @Status, customer_note = @Note, responded_at = @Now WHERE id = @Id AND status = 'pending'
            """, new { Id = workerId, Status = confirm ? "confirmed" : "change_requested", Note = note, Now = now }, ct);

    public async Task<BookingTimeProposal?> GetWaitingTimeProposalAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<TimeProposalRow>($"""
            SELECT {TimeProposalColumns} FROM booking_time_proposals WHERE booking_id = @Id AND status = 'submitted'
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).FirstOrDefault();

    public Task SubmitTimeProposalAsync(Guid bookingId, Guid proposedBy, DateOnly date, string slot, string? note, DateTimeOffset? respondBy,
        DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync($"""
            {WithdrawTimeProposal}
            INSERT INTO booking_time_proposals (id, booking_id, proposed_by, scheduled_date, time_slot, note, status, created_at)
            VALUES (@ProposalId, @Id, @By, @Date::date, @Slot, @Note, 'submitted', @Now);
            UPDATE bookings SET respond_by = @RespondBy, version = version + 1, updated_at = @Now WHERE id = @Id AND @RespondBy IS NOT NULL;
            """, new
        {
            ProposalId = Guid.CreateVersion7(now),
            Id = bookingId,
            By = proposedBy,
            Date = date.ToDateTime(TimeOnly.MinValue),
            Slot = slot,
            Note = note,
            RespondBy = respondBy,
            Now = now,
        }, ct);

    public Task RespondToTimeProposalAsync(Guid proposalId, bool accept, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("UPDATE booking_time_proposals SET status = @Status, responded_at = @Now WHERE id = @Id AND status = 'submitted'",
            new { Id = proposalId, Status = accept ? "accepted" : "declined", Now = now }, ct);

    public Task CompleteAsync(Guid bookingId, Guid providerId, long visitChargePaise, long totalPaise, long? offerDiscountPaise, DateTimeOffset now,
        CancellationToken ct) =>
        // A quotation still waiting is withdrawn: the work finished without it (visit only).
        ExecuteAsync("""
            UPDATE bookings SET status = 'completed', completed_at = @Now, visit_charge_paise = @Visit, total_paise = @Total,
                   offer_discount_paise = @Discount, completion_code = NULL, version = version + 1, updated_at = @Now
            WHERE id = @Id;
            UPDATE quotations SET status = 'withdrawn', updated_at = @Now WHERE booking_id = @Id AND status = 'submitted';
            UPDATE providers SET completed_jobs_count = completed_jobs_count + 1 WHERE id = @ProviderId;
            """, new { Id = bookingId, ProviderId = providerId, Visit = visitChargePaise, Total = totalPaise, Discount = offerDiscountPaise, Now = now },
            ct);

    // Same view rules as AdminBookingViews; @Today is India's date.
    private const string AdminViewFilter = """
        (@View::text IS NULL
         OR (@View = 'current' AND (b.status = 'in_progress' OR (b.status IN ('requested', 'confirmed') AND b.scheduled_date <= @Today::date)))
         OR (@View = 'upcoming' AND b.status IN ('requested', 'confirmed') AND b.scheduled_date > @Today::date)
         OR (@View = 'past' AND b.status IN ('completed', 'declined', 'cancelled', 'expired')))
        """;

    public async Task<AdminBookingCounts> CountForAdminAsync(DateOnly today, CancellationToken ct)
    {
        var row = (await QueryAsync<CountsRow>("""
            SELECT count(*) FILTER (WHERE status = 'in_progress' OR (status IN ('requested', 'confirmed') AND scheduled_date <= @Today::date))::int AS Current,
                   count(*) FILTER (WHERE status IN ('requested', 'confirmed') AND scheduled_date > @Today::date)::int AS Upcoming,
                   count(*) FILTER (WHERE status IN ('completed', 'declined', 'cancelled', 'expired'))::int AS Past,
                   count(*) FILTER (WHERE status IN ('requested', 'confirmed') AND scheduled_date < @Today::date)::int AS Overdue
            FROM bookings
            """, new { Today = today.ToDateTime(TimeOnly.MinValue) }, ct).ConfigureAwait(false))[0];
        return new AdminBookingCounts(row.Current, row.Upcoming, row.Past, row.Overdue);
    }

    private sealed class CountsRow
    {
        public int Current { get; set; }
        public int Upcoming { get; set; }
        public int Past { get; set; }
        public int Overdue { get; set; }
    }

    private static readonly Dictionary<string, string> AdminColumns = new()
    {
        ["scheduled"] = "(b.scheduled_date::text || b.time_slot)",
        ["createdAt"] = "b.created_at",
        ["total"] = "b.total_paise",
        ["code"] = "b.code",
    };

    public async Task<PagedResult<AdminBookingListItem>> ListForAdminAsync(string? status, string? view, DateOnly today, ListQuery list,
        PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        var search = list.Search;
        var digits = search is null ? "" : new string(search.Where(char.IsAsciiDigit).ToArray());
        var order = SqlSort.OrderBy(list.Sort, AdminColumns, """
            CASE WHEN @View IN ('current', 'upcoming') THEN b.scheduled_date END,
                     CASE WHEN @View IN ('current', 'upcoming') THEN b.time_slot END,
                     CASE WHEN @View = 'past' THEN b.scheduled_date END DESC,
                     b.created_at DESC, b.id
            """, "b.id");
        var rows = await QueryAsync<AdminListRow>($"""
            SELECT b.id AS Id, b.code AS Code, b.status AS Status, COALESCE(en.name, c.slug) AS ServiceNameEn,
                   COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi, cu.display_name AS CustomerName, cu.phone_e164 AS CustomerPhone,
                   p.id AS ProviderId, COALESCE(p.business_name, pu.display_name) AS ProviderName, pu.phone_e164 AS ProviderPhone,
                   b.scheduled_date AS ScheduledDate, b.time_slot AS TimeSlot, b.city AS City, b.total_paise AS TotalPaise,
                   b.created_at AS CreatedAt,
                   b.status IN ('requested', 'confirmed') AND b.scheduled_date < @Today::date AS Overdue,
                   count(*) OVER () AS Total
            FROM bookings b
            JOIN providers p ON p.id = b.provider_id
            JOIN users pu ON pu.id = p.user_id
            JOIN users cu ON cu.id = b.customer_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE (@Status::text IS NULL OR b.status = @Status)
              AND (@Search::text IS NULL
                   OR b.code = upper(@Search)
                   OR (@Phone::text IS NOT NULL AND (cu.phone_e164 LIKE @Phone OR pu.phone_e164 LIKE @Phone))
                   OR cu.display_name ILIKE @Name OR pu.display_name ILIKE @Name OR p.business_name ILIKE @Name)
              AND {AdminViewFilter}
            ORDER BY {order}
            OFFSET @Skip LIMIT @Take
            """, new
        {
            Status = status,
            View = view,
            Today = today.ToDateTime(TimeOnly.MinValue),
            Search = search,
            Phone = digits.Length >= 4 ? "%" + digits : null,
            Name = SqlSort.Contains(search),
            page.Skip,
            Take = page.PageSize,
        }, ct).ConfigureAwait(false);

        var items = rows.Select(r => new AdminBookingListItem(r.Id, r.Code, r.Status, r.ServiceNameEn, r.ServiceNameHi, r.CustomerName, r.CustomerPhone,
            r.ProviderId, r.ProviderName, r.ProviderPhone, DateOnly.FromDateTime(r.ScheduledDate), r.TimeSlot, r.City, r.TotalPaise,
            DbTime.ToOffset(r.CreatedAt), r.Overdue)).ToList();
        return new PagedResult<AdminBookingListItem>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<IReadOnlyList<AdminBookingEvent>> GetEventsAsync(Guid bookingId, Guid customerId, Guid providerUserId, CancellationToken ct) =>
        (await QueryAsync<EventRow>("""
            SELECT e.from_status AS FromStatus, e.to_status AS ToStatus, e.actor_user_id AS ActorId, u.display_name AS ActorName,
                   e.note AS Note, e.created_at AS CreatedAt
            FROM booking_events e LEFT JOIN users u ON u.id = e.actor_user_id
            WHERE e.booking_id = @Id
            ORDER BY e.created_at, e.id
            """, new { Id = bookingId }, ct).ConfigureAwait(false))
        .Select(r => new AdminBookingEvent(r.FromStatus, r.ToStatus,
            r.ActorId == customerId ? "customer" : r.ActorId == providerUserId ? "provider" : "admin",
            r.ActorName, r.Note, DbTime.ToOffset(r.CreatedAt))).ToList();

    public Task SetCreditAsync(Guid bookingId, long creditPaise, CancellationToken ct) =>
        ExecuteAsync("UPDATE bookings SET credit_paise = @Credit WHERE id = @Id", new { Id = bookingId, Credit = creditPaise }, ct);

    public async Task<IReadOnlyList<OfferTerms>> GetUsableOffersAsync(Guid customerId, Guid categoryId, Guid cityId, DateTimeOffset now,
        CancellationToken ct) =>
        (await QueryAsync<OfferTermsRow>($"""
            SELECT {OfferTermsColumns}
            FROM offers o
            JOIN users u ON u.id = @CustomerId
            WHERE o.is_active
              AND (o.starts_at IS NULL OR o.starts_at <= @Now)
              AND (o.ends_at IS NULL OR o.ends_at > @Now)
              AND (o.valid_days_after_signup IS NULL OR u.created_at + make_interval(days => o.valid_days_after_signup) > @Now)
              AND (o.region_id IS NULL OR o.region_id = @CityId)
              AND (o.category_id IS NULL OR o.category_id = @CategoryId
                   OR o.category_id = (SELECT parent_id FROM categories WHERE id = @CategoryId))
              AND (SELECT count(*) FROM bookings b
                   WHERE b.offer_id = o.id AND b.customer_id = @CustomerId
                     AND b.status NOT IN ('cancelled', 'declined', 'expired')
                     AND NOT (b.status = 'completed' AND COALESCE(b.offer_discount_paise, 0) = 0)) < o.first_bookings
            ORDER BY o.created_at DESC
            """, new { CustomerId = customerId, CategoryId = categoryId, CityId = cityId, Now = now }, ct).ConfigureAwait(false))
        .Select(r => r.ToModel()).ToList();

    public async Task<OfferTerms?> GetBookingOfferAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<OfferTermsRow>($"""
            SELECT {OfferTermsColumns} FROM bookings b JOIN offers o ON o.id = b.offer_id WHERE b.id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).FirstOrDefault();

    private const string OfferTermsColumns = """
        o.id AS Id, o.discount_kind AS DiscountKind, o.percent_off AS PercentOff, o.flat_off_paise AS FlatOffPaise,
        o.max_discount_paise AS MaxDiscountPaise, o.min_booking_paise AS MinBookingPaise
        """;

    public Task RecordWrongCodeAsync(Guid bookingId, string? newCode, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE bookings
            SET completion_attempts = CASE WHEN @NewCode IS NULL THEN completion_attempts + 1 ELSE 0 END,
                completion_code = COALESCE(@NewCode, completion_code)
            WHERE id = @Id
            """, new { Id = bookingId, NewCode = newCode }, ct);

    public async Task<BookingQuotation?> GetWaitingQuotationAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<QuotationRow>("""
            SELECT id AS Id, kind AS Kind, amount_paise AS AmountPaise, includes_material AS IncludesMaterial, notes AS Notes,
                   expected_finish_date AS ExpectedFinishDate, status AS Status, created_at AS CreatedAt
            FROM quotations WHERE booking_id = @Id AND status = 'submitted'
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).FirstOrDefault();

    public Task SubmitQuotationAsync(Guid bookingId, Guid providerId, string kind, QuotationInput input, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE quotations SET status = 'withdrawn', updated_at = @Now WHERE booking_id = @BookingId AND status = 'submitted';
            INSERT INTO quotations (id, booking_id, provider_id, quote_type, kind, amount_paise, includes_material, notes,
                                    expected_finish_date, status, created_at, updated_at)
            VALUES (@Id, @BookingId, @ProviderId, 'final', @Kind, @Amount, @Material, @Notes, @FinishDate::date, 'submitted', @Now, @Now);
            """, new
        {
            Id = Guid.CreateVersion7(now),
            BookingId = bookingId,
            ProviderId = providerId,
            Kind = kind,
            Amount = input.AmountPaise,
            Material = input.IncludesMaterial,
            input.Notes,
            FinishDate = ToDb(input.ExpectedFinishDate),
            Now = now,
        }, ct);

    public Task RespondToQuotationAsync(Guid bookingId, BookingQuotation quotation, bool accept, DateTimeOffset now, CancellationToken ct) =>
        // Main: sets the agreed amount and (when given) the expected finish date. Extra: adds to the agreed amount.
        ExecuteAsync("""
            UPDATE quotations SET status = @Status, responded_at = @Now, updated_at = @Now WHERE id = @QuotationId;
            UPDATE bookings
            SET agreed_amount_paise = CASE WHEN @Kind = 'extra' THEN agreed_amount_paise + @Amount ELSE @Amount END,
                expected_finish_date = COALESCE(@FinishDate::date, expected_finish_date),
                version = version + 1, updated_at = @Now
            WHERE id = @BookingId AND @Accept;
            """, new
        {
            BookingId = bookingId,
            QuotationId = quotation.Id,
            Status = accept ? "accepted" : "declined",
            Accept = accept,
            quotation.Kind,
            Amount = quotation.AmountPaise,
            FinishDate = ToDb(quotation.ExpectedFinishDate),
            Now = now,
        }, ct);

    public async Task<int> CountUpdatesAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT count(*)::int FROM booking_updates WHERE booking_id = @Id", new { Id = bookingId }, ct).ConfigureAwait(false))[0];

    public async Task AddUpdateAsync(Guid bookingId, Guid authorId, string kind, string note, DateOnly? nextVisitDate, DateOnly? newFinishDate,
        IReadOnlyList<UpdatePhoto> photos, DateTimeOffset now, CancellationToken ct)
    {
        var updateId = Guid.CreateVersion7(now);
        await ExecuteAsync("""
            INSERT INTO booking_updates (id, booking_id, author_user_id, kind, note, next_visit_date, new_finish_date, created_at)
            VALUES (@Id, @BookingId, @AuthorId, @Kind, @Note, @NextVisit::date, @NewFinish::date, @Now);
            UPDATE bookings SET expected_finish_date = @NewFinish::date, version = version + 1, updated_at = @Now
            WHERE id = @BookingId AND @NewFinish::date IS NOT NULL;
            """, new
        {
            Id = updateId,
            BookingId = bookingId,
            AuthorId = authorId,
            Kind = kind,
            Note = note,
            NextVisit = ToDb(nextVisitDate),
            NewFinish = ToDb(newFinishDate),
            Now = now,
        }, ct).ConfigureAwait(false);

        foreach (var photo in photos)
        {
            var fileId = Guid.CreateVersion7(now);
            await ExecuteAsync("""
                INSERT INTO files (id, owner_user_id, purpose, storage_key, content_type, size_bytes, status, uploaded_at)
                VALUES (@FileId, @UserId, 'booking_photo', @Key, @ContentType, @Size, 'uploaded', @Now);
                INSERT INTO booking_photos (booking_id, file_id, kind, update_id, created_at) VALUES (@BookingId, @FileId, 'progress', @UpdateId, @Now);
                """, new
            {
                FileId = fileId,
                UserId = authorId,
                Key = photo.StorageKey,
                photo.ContentType,
                Size = photo.SizeBytes,
                BookingId = bookingId,
                UpdateId = updateId,
                Now = now,
            }, ct).ConfigureAwait(false);
        }
    }

    public async Task<BookingPaymentSummary> GetPaymentSummaryAsync(Guid bookingId, CancellationToken ct) =>
        (await QueryAsync<BookingPaymentSummary>("""
            SELECT (SELECT count(*)::int FROM booking_payments p WHERE p.booking_id = b.id) AS Count,
                   (SELECT COALESCE(sum(p.amount_paise), 0)::bigint FROM booking_payments p
                    WHERE p.booking_id = b.id AND p.status <> 'disputed') AS RecordedPaise,
                   CASE WHEN b.status = 'completed'
                        THEN GREATEST(0, b.total_paise - COALESCE(b.offer_discount_paise, 0) - COALESCE(b.credit_paise, 0)) END AS FinalPayablePaise
            FROM bookings b WHERE b.id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false))[0];

    public Task AddPaymentAsync(Guid bookingId, Guid recordedBy, PaymentInput input, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO booking_payments (id, booking_id, amount_paise, method, note, recorded_by, status, created_at)
            VALUES (@Id, @BookingId, @Amount, @Method, @Note, @RecordedBy, 'pending', @Now)
            """, new
        {
            Id = Guid.CreateVersion7(now),
            BookingId = bookingId,
            Amount = input.AmountPaise,
            input.Method,
            input.Note,
            RecordedBy = recordedBy,
            Now = now,
        }, ct);

    public async Task<bool> RespondToPaymentAsync(Guid bookingId, Guid paymentId, bool confirm, DateTimeOffset now, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        var changed = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE booking_payments SET status = @Status, responded_at = @Now
            WHERE id = @Id AND booking_id = @BookingId AND status = 'pending'
            """, new { Id = paymentId, BookingId = bookingId, Status = confirm ? "confirmed" : "disputed", Now = now }, session.Transaction,
            cancellationToken: ct)).ConfigureAwait(false);
        return changed == 1;
    }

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
                   b.category_id AS ServiceId, c.slug AS ServiceSlug, COALESCE(en.name, c.slug) AS ServiceNameEn, COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi,
                   b.pricing_type AS PricingType, b.price_min_paise AS PriceMinPaise, b.price_max_paise AS PriceMaxPaise, b.unit AS Unit,
                   b.visit_fee_paise AS VisitFeePaise, b.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise,
                   b.address_line AS AddressLine, b.locality AS Locality, b.city AS City, b.pincode AS Pincode,
                   b.scheduled_date AS ScheduledDate, b.time_slot AS TimeSlot, b.preferred_slots AS PreferredSlots,
                   b.respond_by AS RespondBy, b.expected_finish_date AS ExpectedFinishDate, b.expired_at AS ExpiredAt,
                   b.declined_at AS DeclinedAt, b.cancelled_at AS CancelledAt,
                   b.customer_note AS CustomerNote,
                   b.agreed_amount_paise AS AgreedAmountPaise, b.visit_charge_paise AS VisitChargePaise, b.total_paise AS TotalPaise,
                   b.completion_code AS CompletionCode, b.cancelled_by AS CancelledBy, b.cancellation_reason AS Reason,
                   b.created_at AS CreatedAt, b.confirmed_at AS ConfirmedAt, b.started_at AS StartedAt, b.completed_at AS CompletedAt,
                   o.name_en AS OfferNameEn, o.name_hi AS OfferNameHi, o.discount_kind AS OfferDiscountKind, o.percent_off AS OfferPercentOff,
                   o.flat_off_paise AS OfferFlatOffPaise, o.max_discount_paise AS OfferMaxDiscountPaise,
                   o.min_booking_paise AS OfferMinBookingPaise, b.offer_discount_paise AS OfferDiscountPaise,
                   b.credit_paise AS CreditPaise, p.account_type AS ProviderAccountType, b.start_code AS StartCode
            FROM bookings b
            JOIN providers p ON p.id = b.provider_id
            JOIN users pu ON pu.id = p.user_id
            JOIN users cu ON cu.id = b.customer_id
            LEFT JOIN offers o ON o.id = b.offer_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE b.id = @Id
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;

        // Every quotation the customer has answered or is answering (withdrawn revisions are history), oldest first.
        var quotations = (await QueryAsync<QuotationRow>("""
            SELECT id AS Id, kind AS Kind, amount_paise AS AmountPaise, includes_material AS IncludesMaterial, notes AS Notes,
                   expected_finish_date AS ExpectedFinishDate, status AS Status, created_at AS CreatedAt
            FROM quotations WHERE booking_id = @Id AND status IN ('submitted', 'accepted', 'declined')
            ORDER BY created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(q => q.ToModel()).ToList();

        var photoRows = await QueryAsync<PhotoListRow>("""
            SELECT bp.file_id AS FileId, bp.kind AS Kind, bp.update_id AS UpdateId FROM booking_photos bp
            JOIN files f ON f.id = bp.file_id AND f.status = 'uploaded'
            WHERE bp.booking_id = @Id ORDER BY bp.created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false);
        var photos = photoRows.Where(p => p.UpdateId is null).Select(p => new BookingPhoto(p.FileId, p.Kind)).ToList();

        var updates = (await QueryAsync<UpdateRow>("""
            SELECT id AS Id, kind AS Kind, note AS Note, next_visit_date AS NextVisitDate, new_finish_date AS NewFinishDate, created_at AS CreatedAt
            FROM booking_updates WHERE booking_id = @Id ORDER BY created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false))
            .Select(u => u.ToModel(photoRows.Where(p => p.UpdateId == u.Id).Select(p => p.FileId).ToList())).ToList();

        // Suggested times the customer answered or is answering (replaced ones are history), oldest first.
        var proposals = (await QueryAsync<TimeProposalRow>($"""
            SELECT {TimeProposalColumns} FROM booking_time_proposals
            WHERE booking_id = @Id AND status IN ('submitted', 'accepted', 'declined')
            ORDER BY created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(p => p.ToModel()).ToList();

        var payments = (await QueryAsync<PaymentRow>("""
            SELECT id AS Id, amount_paise AS AmountPaise, method AS Method, note AS Note, status AS Status, created_at AS CreatedAt
            FROM booking_payments WHERE booking_id = @Id ORDER BY created_at
            """, new { Id = bookingId }, ct).ConfigureAwait(false)).Select(p => p.ToModel()).ToList();
        var paid = payments.Where(p => p.Status == "confirmed").Sum(p => p.AmountPaise);

        var r = rows[0];
        var detail = new BookingDetail(r.Id, r.Code, r.Status, "", r.ProviderId, r.ProviderName, r.ProviderBusinessName, r.ProviderPhotoId,
            r.ProviderPmVishwakarma, r.ProviderPhone, r.CustomerName, r.CustomerPhone, r.ServiceId, r.ServiceSlug, r.ServiceNameEn, r.ServiceNameHi, r.PricingType,
            r.PriceMinPaise, r.PriceMaxPaise, r.Unit, r.VisitFeePaise, r.VisitFeeWaivedAbovePaise, r.AddressLine, r.Locality, r.City, r.Pincode,
            DateOnly.FromDateTime(r.ScheduledDate), r.TimeSlot, r.PreferredSlots, DbTime.ToOffset(r.RespondBy), ToDate(r.ExpectedFinishDate),
            r.CustomerNote, r.AgreedAmountPaise, r.VisitChargePaise, r.TotalPaise, r.CompletionCode, r.CancelledBy, r.Reason,
            DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.ConfirmedAt), DbTime.ToOffset(r.StartedAt), DbTime.ToOffset(r.CompletedAt),
            DbTime.ToOffset(r.ExpiredAt), proposals, quotations, photos, updates, payments, paid,
            r.OfferNameEn is null ? null : new BookingOffer(r.OfferNameEn, r.OfferNameHi, r.OfferDiscountKind ?? "", r.OfferPercentOff,
                r.OfferFlatOffPaise, r.OfferMaxDiscountPaise, r.OfferMinBookingPaise ?? 0, r.OfferDiscountPaise),
            r.CreditPaise)
        {
            // Unmasked: every worker with phone numbers and the start code; BookingViews masks by viewer.
            ProviderAccountType = r.ProviderAccountType,
            WorkerHistory = r.ProviderAccountType == "business" ? await GetWorkersAsync(bookingId, ct).ConfigureAwait(false) : null,
            StartCode = r.StartCode,
            DeclinedAt = DbTime.ToOffset(r.DeclinedAt),
            CancelledAt = DbTime.ToOffset(r.CancelledAt),
        };
        return (detail, r.CustomerId, r.ProviderUserId);
    }

    public Task<PagedResult<BookingListItem>> ListForCustomerAsync(Guid customerId, bool active, ListQuery list, PageRequest page,
        CancellationToken ct) =>
        ListAsync("b.customer_id = @OwnerId", "CASE WHEN p.account_type = 'business' THEN COALESCE(p.business_name, pu.display_name) ELSE pu.display_name END", "pu.display_name ILIKE @Text OR p.business_name ILIKE @Text", customerId,
            active, list, page, ct);

    public Task<PagedResult<BookingListItem>> ListForProviderAsync(Guid providerId, bool active, ListQuery list, PageRequest page,
        CancellationToken ct) =>
        ListAsync("b.provider_id = @OwnerId", "cu.display_name", "cu.display_name ILIKE @Text", providerId, active, list, page, ct);

    private static readonly Dictionary<string, string> OwnColumns = new()
    {
        ["scheduled"] = "(b.scheduled_date::text || COALESCE(b.time_slot, ''))",
        ["createdAt"] = "b.created_at",
        ["total"] = "b.total_paise",
        ["code"] = "b.code",
    };

    // ownerFilter, counterpart and counterpartSearch are fixed SQL fragments from this class, never user input. Phone numbers are
    // not searched: they are only shared once a booking is confirmed.
    private async Task<PagedResult<BookingListItem>> ListAsync(string ownerFilter, string counterpart, string counterpartSearch, Guid ownerId,
        bool active, ListQuery list, PageRequest page, CancellationToken ct)
    {
        var statusFilter = active ? $"b.status IN {ActiveStatuses}" : $"b.status NOT IN {ActiveStatuses}";
        var order = SqlSort.OrderBy(list.Sort, OwnColumns, active ? "b.scheduled_date, b.created_at, b.id" : "b.created_at DESC, b.id", "b.id");
        var rows = await QueryAsync<ListRow>($"""
            SELECT b.id AS Id, b.code AS Code, b.status AS Status, COALESCE(en.name, c.slug) AS ServiceNameEn,
                   COALESCE(hi.name, en.name, c.slug) AS ServiceNameHi, {counterpart} AS CounterpartName,
                   b.scheduled_date AS ScheduledDate, b.time_slot AS TimeSlot, b.preferred_slots AS PreferredSlots,
                   b.city AS City, b.locality AS Locality,
                   EXISTS (SELECT 1 FROM quotations q WHERE q.booking_id = b.id AND q.status = 'submitted') AS QuotationWaiting,
                   EXISTS (SELECT 1 FROM booking_time_proposals t WHERE t.booking_id = b.id AND t.status = 'submitted') AS TimeProposalWaiting,
                   b.total_paise AS TotalPaise, b.expected_finish_date AS ExpectedFinishDate, b.created_at AS CreatedAt,
                   count(*) OVER () AS Total
            FROM bookings b
            JOIN providers p ON p.id = b.provider_id
            JOIN users pu ON pu.id = p.user_id
            JOIN users cu ON cu.id = b.customer_id
            JOIN categories c ON c.id = b.category_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE {ownerFilter} AND {statusFilter}
              AND (@Search::text IS NULL OR b.code ILIKE @Text OR en.name ILIKE @Text OR hi.name ILIKE @Text
                   OR b.city ILIKE @Text OR b.locality ILIKE @Text OR {counterpartSearch})
            ORDER BY {order}
            OFFSET @Skip LIMIT @Take
            """, new { OwnerId = ownerId, Search = list.Search, Text = SqlSort.Contains(list.Search), page.Skip, Take = page.PageSize }, ct)
            .ConfigureAwait(false);

        var items = rows.Select(r => new BookingListItem(r.Id, r.Code, r.Status, r.ServiceNameEn, r.ServiceNameHi, r.CounterpartName,
            DateOnly.FromDateTime(r.ScheduledDate), r.TimeSlot, r.PreferredSlots, r.City, r.Locality, r.QuotationWaiting, r.TimeProposalWaiting,
            r.TotalPaise, ToDate(r.ExpectedFinishDate), DbTime.ToOffset(r.CreatedAt))).ToList();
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
        long? PriceMaxPaise, string? Unit, long? VisitFeeWaivedAbovePaise, long? VisitFeePaise);

    private const string TimeProposalColumns = """
        id AS Id, scheduled_date AS ScheduledDate, time_slot AS TimeSlot, note AS Note, status AS Status, created_at AS CreatedAt,
        responded_at AS RespondedAt
        """;

    private sealed class StateRow
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Status { get; set; } = "";
        public Guid CustomerId { get; set; }
        public Guid ProviderId { get; set; }
        public Guid ProviderUserId { get; set; }
        public string PricingType { get; set; } = "";
        public long? VisitFeePaise { get; set; }
        public long? VisitFeeWaivedAbovePaise { get; set; }
        public long? AgreedAmountPaise { get; set; }
        public string? CompletionCode { get; set; }
        public int CompletionAttempts { get; set; }
        public DateTime ScheduledDate { get; set; }
        public string? TimeSlot { get; set; }
        public string[] PreferredSlots { get; set; } = [];
        public string ProviderAccountType { get; set; } = "individual";
        public string? StartCode { get; set; }
        public int StartAttempts { get; set; }

        public BookingState ToModel() =>
            new(Id, Code, Status, CustomerId, ProviderId, ProviderUserId, PricingType, VisitFeePaise, VisitFeeWaivedAbovePaise, AgreedAmountPaise,
                CompletionCode, CompletionAttempts, DateOnly.FromDateTime(ScheduledDate), TimeSlot, PreferredSlots, ProviderAccountType, StartCode,
                StartAttempts);
    }

    private sealed class WorkerRow
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Status { get; set; } = "";
        public string? CustomerNote { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? RespondedAt { get; set; }
    }

    private sealed class TimeProposalRow
    {
        public Guid Id { get; set; }
        public DateTime ScheduledDate { get; set; }
        public string TimeSlot { get; set; } = "";
        public string? Note { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? RespondedAt { get; set; }

        public BookingTimeProposal ToModel() =>
            new(Id, DateOnly.FromDateTime(ScheduledDate), TimeSlot, Note, Status, DbTime.ToOffset(CreatedAt), DbTime.ToOffset(RespondedAt));
    }

    private sealed record PhotoRow(string StorageKey, string ContentType, Guid CustomerId, Guid ProviderUserId);

    private sealed record PhotoListRow(Guid FileId, string Kind, Guid? UpdateId);

    private static DateTime? ToDb(DateOnly? date) => date?.ToDateTime(TimeOnly.MinValue);

    private static DateOnly? ToDate(DateTime? value) => value is { } v ? DateOnly.FromDateTime(v) : null;

    private sealed class UpdateRow
    {
        public Guid Id { get; set; }
        public string Kind { get; set; } = "";
        public string Note { get; set; } = "";
        public DateTime? NextVisitDate { get; set; }
        public DateTime? NewFinishDate { get; set; }
        public DateTime CreatedAt { get; set; }

        public BookingUpdate ToModel(IReadOnlyList<Guid> photoIds) =>
            new(Id, Kind, Note, ToDate(NextVisitDate), ToDate(NewFinishDate), DbTime.ToOffset(CreatedAt), photoIds);
    }

    private sealed class PaymentRow
    {
        public Guid Id { get; set; }
        public long AmountPaise { get; set; }
        public string Method { get; set; } = "";
        public string? Note { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }

        public BookingPayment ToModel() => new(Id, AmountPaise, Method, Note, Status, DbTime.ToOffset(CreatedAt));
    }

    private sealed class QuotationRow
    {
        public Guid Id { get; set; }
        public string Kind { get; set; } = "";
        public long AmountPaise { get; set; }
        public bool IncludesMaterial { get; set; }
        public string? Notes { get; set; }
        public DateTime? ExpectedFinishDate { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }

        public BookingQuotation ToModel() =>
            new(Id, Kind, AmountPaise, IncludesMaterial, Notes, ToDate(ExpectedFinishDate), Status, DbTime.ToOffset(CreatedAt));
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
        public string? TimeSlot { get; set; }
        public string[] PreferredSlots { get; set; } = [];
        public string City { get; set; } = "";
        public string? Locality { get; set; }
        public bool QuotationWaiting { get; set; }
        public bool TimeProposalWaiting { get; set; }
        public long? TotalPaise { get; set; }
        public DateTime? ExpectedFinishDate { get; set; }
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
        public string ServiceSlug { get; set; } = "";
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
        public string? TimeSlot { get; set; }
        public string[] PreferredSlots { get; set; } = [];
        public DateTime? RespondBy { get; set; }
        public DateTime? ExpectedFinishDate { get; set; }
        public DateTime? ExpiredAt { get; set; }
        public DateTime? DeclinedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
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
        public string? OfferNameEn { get; set; }
        public string? OfferNameHi { get; set; }
        public string? OfferDiscountKind { get; set; }
        public int? OfferPercentOff { get; set; }
        public long? OfferFlatOffPaise { get; set; }
        public long? OfferMaxDiscountPaise { get; set; }
        public long? OfferMinBookingPaise { get; set; }
        public long? OfferDiscountPaise { get; set; }
        public long? CreditPaise { get; set; }
        public string ProviderAccountType { get; set; } = "individual";
        public string? StartCode { get; set; }
    }

    private sealed class AdminListRow
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Status { get; set; } = "";
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public string? CustomerName { get; set; }
        public string CustomerPhone { get; set; } = "";
        public Guid ProviderId { get; set; }
        public string? ProviderName { get; set; }
        public string ProviderPhone { get; set; } = "";
        public DateTime ScheduledDate { get; set; }
        public string? TimeSlot { get; set; }
        public string City { get; set; } = "";
        public long? TotalPaise { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool Overdue { get; set; }
        public long Total { get; set; }
    }

    private sealed class EventRow
    {
        public string? FromStatus { get; set; }
        public string ToStatus { get; set; } = "";
        public Guid? ActorId { get; set; }
        public string? ActorName { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    private sealed class OfferTermsRow
    {
        public Guid Id { get; set; }
        public string DiscountKind { get; set; } = "";
        public int? PercentOff { get; set; }
        public long? FlatOffPaise { get; set; }
        public long? MaxDiscountPaise { get; set; }
        public long MinBookingPaise { get; set; }

        public OfferTerms ToModel() => new(Id, DiscountKind, PercentOff, FlatOffPaise, MaxDiscountPaise, MinBookingPaise);
    }
}
