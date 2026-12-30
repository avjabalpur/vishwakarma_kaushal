using System.Text.Json;
using Dapper;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Infrastructure.Catalog;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Providers;

public sealed class ProviderRepository(DbSession session) : IProviderRepository
{
    private const string OpenStatuses = "('draft', 'submitted', 'under_review', 'changes_requested')";

    internal const string ProfileSelect = """
        SELECT p.id AS Id, COALESCE(u.display_name, '') AS DisplayName, p.business_name AS BusinessName, p.bio AS Bio,
               p.experience_years AS ExperienceYears, p.base_region_id AS BaseRegionId,
               ST_Y(p.base_location::geometry) AS Latitude, ST_X(p.base_location::geometry) AS Longitude,
               p.service_radius_km AS ServiceRadiusKm, p.status AS Status, p.is_available AS IsAvailable,
               COALESCE((SELECT array_agg(l.locale ORDER BY l.locale) FROM provider_languages l WHERE l.provider_id = p.id), '{}') AS Languages,
               p.rating_avg AS RatingAvg, p.rating_count AS RatingCount, p.completed_jobs_count AS CompletedJobsCount,
               p.suspension_reason AS SuspensionReason, p.profile_photo_file_id AS PhotoId,
               p.account_type AS AccountType, p.team_size_band AS TeamSizeBand,
               p.business_terms_accepted_at IS NOT NULL AS BusinessTermsAccepted,
               p.visit_fee_paise AS VisitFeePaise, p.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise
        FROM providers p
        JOIN users u ON u.id = p.user_id
        """;

    internal const string ServiceSelect = """
        SELECT s.id AS Id, s.category_id AS CategoryId,
               COALESCE(en.name, c.slug) AS CategoryNameEn, COALESCE(hi.name, en.name, c.slug) AS CategoryNameHi,
               s.pricing_type AS PricingType, s.price_min_paise AS PriceMinPaise, s.price_max_paise AS PriceMaxPaise,
               s.unit AS Unit, s.notes AS Notes, s.is_active AS IsActive
        FROM provider_services s
        JOIN categories c ON c.id = s.category_id
        LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
        LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
        """;

    private const string ApplicationSelect = """
        SELECT id AS Id, status AS Status, submitted_at AS SubmittedAt, decided_at AS DecidedAt, decision_reason AS DecisionReason
        FROM verification_applications
        """;

    public async Task<Guid?> GetProviderIdAsync(Guid userId, CancellationToken ct) =>
        (await QueryAsync<Guid?>("SELECT id FROM providers WHERE user_id = @UserId AND deleted_at IS NULL", new { UserId = userId }, ct)
            .ConfigureAwait(false)).FirstOrDefault();

    public async Task<ProviderProfileDto?> GetProfileAsync(Guid providerId, CancellationToken ct)
    {
        var rows = await QueryAsync<ProfileRow>(ProfileSelect + " WHERE p.id = @Id", new { Id = providerId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0].ToDto();
    }

    public async Task<IReadOnlyList<ProviderServiceDto>> GetServicesAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<ServiceRow>(ServiceSelect + " WHERE s.provider_id = @Id ORDER BY en.name", new { Id = providerId }, ct)
            .ConfigureAwait(false)).Select(r => r.ToDto()).ToList();

    public async Task<ApplicationDto?> GetOpenApplicationAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<ApplicationRow>(ApplicationSelect + $" WHERE provider_id = @Id AND status IN {OpenStatuses}", new { Id = providerId }, ct)
            .ConfigureAwait(false)).Select(r => r.ToDto()).FirstOrDefault();

    public async Task<ApplicationDto?> GetLastDecidedApplicationAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<ApplicationRow>(ApplicationSelect + " WHERE provider_id = @Id AND status IN ('approved', 'rejected') ORDER BY decided_at DESC LIMIT 1",
            new { Id = providerId }, ct).ConfigureAwait(false)).Select(r => r.ToDto()).FirstOrDefault();

    public async Task<CommunityDetailsDto?> GetCommunityAsync(Guid applicationId, CancellationToken ct) =>
        (await QueryAsync<CommunityDetailsDto>("""
            SELECT sub_community AS SubCommunity, samaj_name AS SamajName, samaj_city AS SamajCity,
                   reference_name AS ReferenceName, reference_phone_e164 AS ReferencePhone
            FROM community_details WHERE application_id = @Id
            """, new { Id = applicationId }, ct).ConfigureAwait(false)).FirstOrDefault();

    public async Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid applicationId, CancellationToken ct) =>
        (await QueryAsync<DocumentRow>("""
            SELECT d.id AS Id, e.code AS EvidenceTypeCode, f.content_type AS ContentType, COALESCE(f.size_bytes, 0) AS SizeBytes,
                   d.review_status AS ReviewStatus, d.review_note AS ReviewNote, d.created_at AS UploadedAt
            FROM verification_documents d
            JOIN evidence_types e ON e.id = d.evidence_type_id
            JOIN files f ON f.id = d.file_id
            WHERE d.application_id = @Id AND d.removed_at IS NULL AND f.status = 'uploaded'
            ORDER BY e.sort_order, d.created_at
            """, new { Id = applicationId }, ct).ConfigureAwait(false)).Select(r => r.ToDto()).ToList();

    public async Task<IReadOnlyList<EvidenceTypeDto>> GetEvidenceTypesAsync(CancellationToken ct) =>
        await QueryAsync<EvidenceTypeDto>("""
            SELECT e.code AS Code, e.category AS Category, e.is_required AS IsRequired,
                   COALESCE(en.name, e.code) AS NameEn, COALESCE(hi.name, en.name, e.code) AS NameHi,
                   en.help_text AS HelpEn, COALESCE(hi.help_text, en.help_text) AS HelpHi
            FROM evidence_types e
            LEFT JOIN evidence_type_translations en ON en.evidence_type_id = e.id AND en.locale = 'en'
            LEFT JOIN evidence_type_translations hi ON hi.evidence_type_id = e.id AND hi.locale = 'hi'
            WHERE e.is_active
            ORDER BY e.sort_order
            """, new { }, ct).ConfigureAwait(false);

    public Task LockAsync(Guid providerId, CancellationToken ct) =>
        QueryAsync<Guid>("SELECT id FROM providers WHERE id = @Id FOR UPDATE", new { Id = providerId }, ct);

    public async Task<Guid?> CreateProviderAsync(Guid userId, string displayName, DateTimeOffset now, CancellationToken ct)
    {
        var id = Guid.CreateVersion7(now);
        var created = await QueryAsync<Guid>("INSERT INTO providers (id, user_id) VALUES (@Id, @UserId) ON CONFLICT (user_id) DO NOTHING RETURNING id",
            new { Id = id, UserId = userId }, ct).ConfigureAwait(false);
        if (created.Count == 0) return null;

        await ExecuteAsync("""
            UPDATE users SET display_name = @Name WHERE id = @UserId;
            INSERT INTO provider_languages (provider_id, locale) VALUES (@Id, 'hi'), (@Id, 'en');
            INSERT INTO user_roles (user_id, role_code) VALUES (@UserId, 'provider') ON CONFLICT DO NOTHING;
            """, new { Id = id, UserId = userId, Name = displayName }, ct).ConfigureAwait(false);
        await CreateDraftApplicationAsync(id, now, ct).ConfigureAwait(false);
        return id;
    }

    public async Task<Guid> CreateDraftApplicationAsync(Guid providerId, DateTimeOffset now, CancellationToken ct)
    {
        var id = Guid.CreateVersion7(now);
        await ExecuteAsync("INSERT INTO verification_applications (id, provider_id) VALUES (@Id, @ProviderId)",
            new { Id = id, ProviderId = providerId }, ct).ConfigureAwait(false);
        return id;
    }

    public async Task<(double Latitude, double Longitude)?> GetOfferedCityCenterAsync(Guid regionId, Guid providerId, CancellationToken ct)
    {
        var rows = await QueryAsync<PointRow>("""
            SELECT ST_Y(center::geometry) AS Latitude, ST_X(center::geometry) AS Longitude
            FROM regions
            WHERE id = @Id AND kind = 'city' AND center IS NOT NULL
              AND (operating_status IN ('onboarding', 'live')
                   OR id = (SELECT base_region_id FROM providers WHERE id = @ProviderId))
            """, new { Id = regionId, ProviderId = providerId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].Latitude, rows[0].Longitude);
    }

    public Task UpdateProfileAsync(Guid providerId, ProfileInput input, double latitude, double longitude, DateTimeOffset now, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ExecuteAsync("""
            UPDATE users SET display_name = @DisplayName WHERE id = (SELECT user_id FROM providers WHERE id = @Id);
            UPDATE providers SET business_name = @BusinessName, bio = @Bio,
                   experience_years = @ExperienceYears, base_region_id = @BaseRegionId,
                   base_location = ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography,
                   service_radius_km = @ServiceRadiusKm, account_type = @AccountType, team_size_band = @TeamSizeBand,
                   business_terms_accepted_at = CASE WHEN @AccountType = 'business' THEN COALESCE(business_terms_accepted_at, @Now) END,
                   version = version + 1
            WHERE id = @Id;
            DELETE FROM provider_languages WHERE provider_id = @Id AND locale <> ALL(@Languages);
            INSERT INTO provider_languages (provider_id, locale) SELECT @Id, l FROM unnest(@Languages) AS l ON CONFLICT DO NOTHING;
            """, new
        {
            Id = providerId,
            input.DisplayName,
            input.BusinessName,
            input.Bio,
            ExperienceYears = (short?)input.ExperienceYears,
            input.BaseRegionId,
            Latitude = latitude,
            Longitude = longitude,
            ServiceRadiusKm = (short)input.ServiceRadiusKm!.Value,
            Languages = (input.Languages ?? []).ToArray(),
            input.AccountType,
            input.TeamSizeBand,
            Now = now,
        }, ct);
    }

    public Task UpdateVisitFeeAsync(Guid providerId, long? visitFeePaise, long? waivedAbovePaise, CancellationToken ct) =>
        ExecuteAsync("UPDATE providers SET visit_fee_paise = @Fee, visit_fee_waived_above_paise = @Waiver WHERE id = @Id",
            new { Id = providerId, Fee = visitFeePaise, Waiver = waivedAbovePaise }, ct);

    public async Task<VisitFeeRequestDto?> GetLatestVisitFeeRequestAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<VisitFeeRequestRow>("""
            SELECT id AS Id, from_visit_fee_paise AS FromVisitFeePaise, from_waived_above_paise AS FromWaivedAbovePaise,
                   visit_fee_paise AS VisitFeePaise, waived_above_paise AS WaivedAbovePaise, reason AS Reason, status AS Status,
                   decision_reason AS DecisionReason, created_at AS CreatedAt, decided_at AS DecidedAt
            FROM visit_fee_requests WHERE provider_id = @Id ORDER BY created_at DESC LIMIT 1
            """, new { Id = providerId }, ct).ConfigureAwait(false))
        .Select(r => new VisitFeeRequestDto(r.Id, r.FromVisitFeePaise, r.FromWaivedAbovePaise, r.VisitFeePaise, r.WaivedAbovePaise, r.Reason,
            r.Status, r.DecisionReason, DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.DecidedAt))).FirstOrDefault();

    public Task CreateVisitFeeRequestAsync(Guid providerId, long? fromVisitFeePaise, long? fromWaivedAbovePaise, VisitFeeRequestInput input,
        DateTimeOffset now, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ExecuteAsync("""
            INSERT INTO visit_fee_requests (id, provider_id, from_visit_fee_paise, from_waived_above_paise, visit_fee_paise, waived_above_paise,
                                            reason, status, created_at)
            VALUES (@RequestId, @Id, @FromFee, @FromWaiver, @Fee, @Waiver, @Reason, 'pending', @Now)
            """, new
        {
            RequestId = Guid.CreateVersion7(now),
            Id = providerId,
            FromFee = fromVisitFeePaise,
            FromWaiver = fromWaivedAbovePaise,
            Fee = input.VisitFeePaise,
            Waiver = input.WaivedAbovePaise,
            input.Reason,
            Now = now,
        }, ct);
    }

    public async Task<bool> WithdrawVisitFeeRequestAsync(Guid providerId, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE visit_fee_requests SET status = 'withdrawn' WHERE provider_id = @Id AND status = 'pending'",
            new { Id = providerId }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false) == 1;
    }

    private sealed class VisitFeeRequestRow
    {
        public Guid Id { get; set; }
        public long? FromVisitFeePaise { get; set; }
        public long? FromWaivedAbovePaise { get; set; }
        public long? VisitFeePaise { get; set; }
        public long? WaivedAbovePaise { get; set; }
        public string Reason { get; set; } = "";
        public string Status { get; set; } = "";
        public string? DecisionReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DecidedAt { get; set; }
    }

    public async Task<AccountTypeRequestDto?> GetLatestAccountTypeRequestAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<AccountTypeRequestRow>("""
            SELECT id AS Id, requested_type AS RequestedType, business_name AS BusinessName, team_size_band AS TeamSizeBand, note AS Note,
                   status AS Status, decision_reason AS DecisionReason, created_at AS CreatedAt, decided_at AS DecidedAt
            FROM account_type_requests WHERE provider_id = @Id ORDER BY created_at DESC LIMIT 1
            """, new { Id = providerId }, ct).ConfigureAwait(false))
        .Select(r => new AccountTypeRequestDto(r.Id, r.RequestedType, r.BusinessName, r.TeamSizeBand, r.Note, r.Status, r.DecisionReason,
            DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.DecidedAt))).FirstOrDefault();

    public Task CreateAccountTypeRequestAsync(Guid providerId, AccountTypeRequestInput input, DateTimeOffset now, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var business = input.AccountType == "business";
        return ExecuteAsync("""
            INSERT INTO account_type_requests (id, provider_id, requested_type, business_name, team_size_band, terms_accepted_at, note, status, created_at)
            VALUES (@RequestId, @Id, @Type, @Name, @Band, @TermsAt, @Note, 'pending', @Now)
            """, new
        {
            RequestId = Guid.CreateVersion7(now),
            Id = providerId,
            Type = input.AccountType,
            Name = input.BusinessName,
            Band = business ? input.TeamSizeBand : null,
            TermsAt = business ? now : (DateTimeOffset?)null,
            input.Note,
            Now = now,
        }, ct);
    }

    public async Task<string?> GetJoiningFeeStatusAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<string>("SELECT status FROM provider_joining_fees WHERE provider_id = @Id", new { Id = providerId }, ct)
            .ConfigureAwait(false)).FirstOrDefault();

    public async Task<bool> WithdrawAccountTypeRequestAsync(Guid providerId, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE account_type_requests SET status = 'withdrawn' WHERE provider_id = @Id AND status = 'pending'",
            new { Id = providerId }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false) == 1;
    }

    private sealed class AccountTypeRequestRow
    {
        public Guid Id { get; set; }
        public string RequestedType { get; set; } = "";
        public string? BusinessName { get; set; }
        public string? TeamSizeBand { get; set; }
        public string? Note { get; set; }
        public string Status { get; set; } = "";
        public string? DecisionReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DecidedAt { get; set; }
    }

    public async Task<IReadOnlyList<Guid>> FindActiveServiceCategoriesAsync(IReadOnlyCollection<Guid> categoryIds, CancellationToken ct) =>
        await QueryAsync<Guid>("""
            SELECT c.id FROM categories c JOIN categories p ON p.id = c.parent_id
            WHERE c.id = ANY(@Ids) AND c.is_active AND p.is_active
            """, new { Ids = categoryIds.ToArray() }, ct).ConfigureAwait(false);

    public async Task<IReadOnlyList<Guid>> FindServicesNotOfferedInCityAsync(Guid providerId, IReadOnlyCollection<Guid> categoryIds, CancellationToken ct) =>
        await QueryAsync<Guid>($"""
            SELECT c.id
            FROM categories c
            JOIN providers pr ON pr.id = @ProviderId
            JOIN regions r ON r.id = pr.base_region_id
            WHERE c.id = ANY(@Ids)
              AND NOT {CatalogSql.ServiceOfferedIn("c", "r")}
              AND NOT EXISTS (SELECT 1 FROM provider_services ps WHERE ps.provider_id = pr.id AND ps.category_id = c.id AND ps.is_active)
            """, new { ProviderId = providerId, Ids = categoryIds.ToArray() }, ct).ConfigureAwait(false);

    public async Task ReplaceServicesAsync(Guid providerId, IReadOnlyList<ServiceInput> services, DateTimeOffset now, CancellationToken ct)
    {
        // Services that are no longer offered are deactivated (bookings may still reference them), others upserted.
        await ExecuteAsync("UPDATE provider_services SET is_active = false WHERE provider_id = @Id AND category_id <> ALL(@Ids) AND is_active",
            new { Id = providerId, Ids = services.Select(s => s.CategoryId).ToArray() }, ct).ConfigureAwait(false);
        foreach (var s in services)
        {
            await ExecuteAsync("""
                INSERT INTO provider_services (id, provider_id, category_id, pricing_type, price_min_paise, price_max_paise, unit, notes, is_active)
                VALUES (@NewId, @ProviderId, @CategoryId, @PricingType, @PriceMinPaise, @PriceMaxPaise, @Unit, @Notes, true)
                ON CONFLICT (provider_id, category_id) DO UPDATE SET
                  pricing_type = EXCLUDED.pricing_type, price_min_paise = EXCLUDED.price_min_paise,
                  price_max_paise = EXCLUDED.price_max_paise, unit = EXCLUDED.unit, notes = EXCLUDED.notes, is_active = true
                """, new
            {
                NewId = Guid.CreateVersion7(now),
                ProviderId = providerId,
                s.CategoryId,
                s.PricingType,
                s.PriceMinPaise,
                s.PriceMaxPaise,
                s.Unit,
                s.Notes,
            }, ct).ConfigureAwait(false);
        }
    }

    public Task UpsertCommunityAsync(Guid applicationId, CommunityInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ExecuteAsync("""
            INSERT INTO community_details (application_id, sub_community, samaj_name, samaj_city, reference_name, reference_phone_e164)
            VALUES (@Id, @SubCommunity, @SamajName, @SamajCity, @ReferenceName, @ReferencePhone)
            ON CONFLICT (application_id) DO UPDATE SET
              sub_community = EXCLUDED.sub_community, samaj_name = EXCLUDED.samaj_name, samaj_city = EXCLUDED.samaj_city,
              reference_name = EXCLUDED.reference_name, reference_phone_e164 = EXCLUDED.reference_phone_e164
            """, new { Id = applicationId, input.SubCommunity, input.SamajName, input.SamajCity, input.ReferenceName, input.ReferencePhone }, ct);
    }

    public async Task<(Guid Id, string Category)?> GetEvidenceTypeAsync(string code, CancellationToken ct)
    {
        var rows = await QueryAsync<EvidenceRow>("SELECT id AS Id, category AS Category FROM evidence_types WHERE code = @Code AND is_active",
            new { Code = code }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].Id, rows[0].Category);
    }

    public async Task<bool> AddDocumentAsync(Guid userId, Guid applicationId, Guid evidenceTypeId, string evidenceCategory,
        string storageKey, string contentType, long sizeBytes, int maxVersions, DateTimeOffset now, CancellationToken ct)
    {
        // One current document per evidence type: the previous upload of this type is marked removed and kept. The application is locked first,
        // so two uploads at once cannot both stay.
        await QueryAsync<Guid>("SELECT id FROM verification_applications WHERE id = @Id FOR UPDATE", new { Id = applicationId }, ct).ConfigureAwait(false);
        var versions = (await QueryAsync<int>(
            "SELECT count(*)::int FROM verification_documents WHERE application_id = @ApplicationId AND evidence_type_id = @EvidenceTypeId",
            new { ApplicationId = applicationId, EvidenceTypeId = evidenceTypeId }, ct).ConfigureAwait(false))[0];
        if (versions >= maxVersions) return false;

        await ExecuteAsync("""
            UPDATE verification_documents SET removed_at = @Now
            WHERE application_id = @ApplicationId AND evidence_type_id = @EvidenceTypeId AND removed_at IS NULL
            """, new { ApplicationId = applicationId, EvidenceTypeId = evidenceTypeId, Now = now }, ct).ConfigureAwait(false);

        var fileId = Guid.CreateVersion7(now);
        var consentId = Guid.CreateVersion7(now);
        await ExecuteAsync("""
            INSERT INTO files (id, owner_user_id, purpose, storage_key, content_type, size_bytes, status, uploaded_at)
            VALUES (@FileId, @UserId, @Purpose, @StorageKey, @ContentType, @SizeBytes, 'uploaded', @Now);
            INSERT INTO consents (id, user_id, consent_type, policy_version, granted_at)
            VALUES (@ConsentId, @UserId, 'document_verification', @PolicyVersion, @Now);
            INSERT INTO verification_documents (id, application_id, evidence_type_id, file_id, consent_id)
            VALUES (@DocumentId, @ApplicationId, @EvidenceTypeId, @FileId, @ConsentId);
            """, new
        {
            FileId = fileId,
            UserId = userId,
            Purpose = evidenceCategory == "identity" ? "identity_document" : "community_evidence",
            StorageKey = storageKey,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Now = now,
            ConsentId = consentId,
            PolicyVersion = "2026-12-30",
            DocumentId = Guid.CreateVersion7(now),
            ApplicationId = applicationId,
            EvidenceTypeId = evidenceTypeId,
        }, ct).ConfigureAwait(false);
        return true;
    }

    public async Task<string?> SetProfilePhotoAsync(Guid providerId, Guid userId, string? storageKey, string? contentType, long sizeBytes,
        DateTimeOffset now, CancellationToken ct)
    {
        // Lock the provider row so two uploads at once cannot both keep the same old file.
        var oldKey = (await QueryAsync<string?>("""
            SELECT f.storage_key FROM providers p LEFT JOIN files f ON f.id = p.profile_photo_file_id
            WHERE p.id = @ProviderId FOR UPDATE OF p
            """, new { ProviderId = providerId }, ct).ConfigureAwait(false)).FirstOrDefault();

        Guid? fileId = storageKey is null ? null : Guid.CreateVersion7(now);
        await ExecuteAsync("""
            UPDATE files SET status = 'deleted', deleted_at = @Now
            WHERE id = (SELECT profile_photo_file_id FROM providers WHERE id = @ProviderId);
            INSERT INTO files (id, owner_user_id, purpose, storage_key, content_type, size_bytes, status, uploaded_at)
            SELECT @FileId, @UserId, 'profile_photo', @StorageKey, @ContentType, @SizeBytes, 'uploaded', @Now WHERE @FileId IS NOT NULL;
            UPDATE providers SET profile_photo_file_id = @FileId, updated_at = @Now WHERE id = @ProviderId;
            """, new
        {
            ProviderId = providerId,
            UserId = userId,
            FileId = fileId,
            StorageKey = storageKey,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Now = now
        }, ct).ConfigureAwait(false);
        return oldKey;
    }

    public async Task<(string StorageKey, string ContentType, string ProviderStatus, Guid OwnerUserId)?> GetProfilePhotoAsync(
        Guid providerId, CancellationToken ct)
    {
        var rows = await QueryAsync<PhotoRow>("""
            SELECT f.storage_key AS StorageKey, f.content_type AS ContentType, p.status AS ProviderStatus, p.user_id AS OwnerUserId
            FROM providers p JOIN files f ON f.id = p.profile_photo_file_id
            WHERE p.id = @ProviderId AND p.deleted_at IS NULL AND f.status = 'uploaded'
            """, new { ProviderId = providerId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].StorageKey, rows[0].ContentType, rows[0].ProviderStatus, rows[0].OwnerUserId);
    }

    private sealed record PhotoRow(string StorageKey, string ContentType, string ProviderStatus, Guid OwnerUserId);

    public async Task<bool> RemoveDocumentAsync(Guid applicationId, Guid documentId, DateTimeOffset now, CancellationToken ct) =>
        (await QueryAsync<Guid>("""
            UPDATE verification_documents SET removed_at = @Now
            WHERE id = @Id AND application_id = @ApplicationId AND removed_at IS NULL
            RETURNING id
            """, new { Id = documentId, ApplicationId = applicationId, Now = now }, ct).ConfigureAwait(false)).Count > 0;

    public Task SetApplicationStatusAsync(Guid applicationId, string fromStatus, string toStatus, Guid actorUserId, string? note,
        DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE verification_applications SET status = @To, version = version + 1,
                   submitted_at = CASE WHEN @To = 'submitted' THEN @Now ELSE submitted_at END,
                   decided_at = CASE WHEN @To IN ('approved', 'rejected') THEN @Now ELSE decided_at END,
                   decided_by = CASE WHEN @To IN ('approved', 'rejected') THEN @Actor ELSE decided_by END,
                   decision_reason = CASE WHEN @To IN ('approved', 'rejected', 'changes_requested') THEN @Note ELSE decision_reason END
            WHERE id = @Id AND status = @From;
            INSERT INTO verification_application_events (id, application_id, from_status, to_status, actor_user_id, note, created_at)
            VALUES (@EventId, @Id, @From, @To, @Actor, @Note, @Now);
            """, new { Id = applicationId, From = fromStatus, To = toStatus, Actor = actorUserId, Note = note, Now = now, EventId = Guid.CreateVersion7(now) }, ct);

    public async Task<(string StorageKey, string ContentType)?> GetOwnDocumentFileAsync(Guid providerId, Guid documentId, CancellationToken ct)
    {
        var rows = await QueryAsync<FileRow>("""
            SELECT f.storage_key AS StorageKey, f.content_type AS ContentType
            FROM verification_documents d
            JOIN verification_applications a ON a.id = d.application_id
            JOIN files f ON f.id = d.file_id
            WHERE d.id = @Id AND a.provider_id = @ProviderId AND d.removed_at IS NULL AND f.status = 'uploaded'
            """, new { Id = documentId, ProviderId = providerId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].StorageKey, rows[0].ContentType);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct)).ConfigureAwait(false)).AsList();
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    internal sealed class ProfileRow
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; } = "";
        public string? BusinessName { get; set; }
        public string? Bio { get; set; }
        public short? ExperienceYears { get; set; }
        public Guid? BaseRegionId { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public short ServiceRadiusKm { get; set; }
        public string Status { get; set; } = "";
        public bool IsAvailable { get; set; }
        public string[] Languages { get; set; } = [];
        public decimal RatingAvg { get; set; }
        public int RatingCount { get; set; }
        public int CompletedJobsCount { get; set; }
        public string? SuspensionReason { get; set; }
        public Guid? PhotoId { get; set; }
        public string AccountType { get; set; } = "individual";
        public string? TeamSizeBand { get; set; }
        public bool BusinessTermsAccepted { get; set; }
        public long? VisitFeePaise { get; set; }
        public long? VisitFeeWaivedAbovePaise { get; set; }

        public ProviderProfileDto ToDto() => new(Id, DisplayName, BusinessName, Bio, ExperienceYears, BaseRegionId, Latitude, Longitude,
            ServiceRadiusKm, Status, IsAvailable, Languages, RatingAvg, RatingCount, CompletedJobsCount, SuspensionReason, PhotoId,
            AccountType, TeamSizeBand, BusinessTermsAccepted, VisitFeePaise, VisitFeeWaivedAbovePaise);
    }

    internal sealed class ServiceRow
    {
        public Guid Id { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryNameEn { get; set; } = "";
        public string CategoryNameHi { get; set; } = "";
        public string PricingType { get; set; } = "";
        public long? PriceMinPaise { get; set; }
        public long? PriceMaxPaise { get; set; }
        public string? Unit { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public ProviderServiceDto ToDto() =>
            new(Id, CategoryId, CategoryNameEn, CategoryNameHi, PricingType, PriceMinPaise, PriceMaxPaise, Unit, Notes, IsActive);
    }

    private sealed class ApplicationRow
    {
        public Guid Id { get; set; }
        public string Status { get; set; } = "";
        public DateTime? SubmittedAt { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? DecisionReason { get; set; }

        public ApplicationDto ToDto() => new(Id, Status, DbTime.ToOffset(SubmittedAt), DbTime.ToOffset(DecidedAt), DecisionReason);
    }

    private sealed class DocumentRow
    {
        public Guid Id { get; set; }
        public string EvidenceTypeCode { get; set; } = "";
        public string ContentType { get; set; } = "";
        public long SizeBytes { get; set; }
        public string ReviewStatus { get; set; } = "";
        public string? ReviewNote { get; set; }
        public DateTime UploadedAt { get; set; }

        public DocumentDto ToDto() => new(Id, EvidenceTypeCode, ContentType, SizeBytes, ReviewStatus, ReviewNote, DbTime.ToOffset(UploadedAt));
    }

    private sealed class PointRow
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

    private sealed class EvidenceRow
    {
        public Guid Id { get; set; }
        public string Category { get; set; } = "";
    }

    private sealed class FileRow
    {
        public string StorageKey { get; set; } = "";
        public string ContentType { get; set; } = "";
    }
}

/// <summary>Writes in-app notifications inside the current transaction.</summary>
public sealed class NotificationWriter(DbSession session, IClock clock) : INotificationWriter
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task AddAsync(Guid userId, string type, object data, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT INTO notifications (id, user_id, type, data) VALUES (@Id, @UserId, @Type, @Data::jsonb)",
            new { Id = Guid.CreateVersion7(clock.UtcNow), UserId = userId, Type = type, Data = JsonSerializer.Serialize(data, Json) },
            session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }
}
