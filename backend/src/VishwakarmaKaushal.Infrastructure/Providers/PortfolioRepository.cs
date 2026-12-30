using Dapper;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Providers;

public sealed class PortfolioRepository(DbSession session) : IPortfolioRepository
{
    public async Task<IReadOnlyList<PortfolioProject>> ListAsync(Guid providerId, bool includeHidden, CancellationToken ct)
    {
        var projects = await QueryAsync<ProjectRow>("""
            SELECT pp.id AS Id, pp.title AS Title, pp.category_id AS CategoryId, en.name AS CategoryNameEn,
                   COALESCE(hi.name, en.name) AS CategoryNameHi, pp.description AS Description, pp.place AS Place,
                   pp.work_year AS Year, pp.status AS Status, pp.hidden_reason AS HiddenReason, pp.created_at AS CreatedAt
            FROM portfolio_projects pp
            LEFT JOIN category_translations en ON en.category_id = pp.category_id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = pp.category_id AND hi.locale = 'hi'
            WHERE pp.provider_id = @Id AND (@All OR pp.status = 'published')
            ORDER BY pp.created_at DESC
            """, new { Id = providerId, All = includeHidden }, ct).ConfigureAwait(false);
        if (projects.Count == 0) return [];

        var photos = await QueryAsync<PhotoRow>("""
            SELECT w.project_id AS ProjectId, w.file_id AS FileId, w.caption AS Caption
            FROM work_photos w JOIN files f ON f.id = w.file_id AND f.status = 'uploaded'
            WHERE w.project_id = ANY(@Ids)
            ORDER BY w.sort_order, w.created_at
            """, new { Ids = projects.Select(p => p.Id).ToArray() }, ct).ConfigureAwait(false);

        return projects.Select(p => new PortfolioProject(p.Id, p.Title, p.CategoryId, p.CategoryNameEn, p.CategoryNameHi, p.Description, p.Place,
            p.Year, p.Status, p.HiddenReason, DbTime.ToOffset(p.CreatedAt),
            photos.Where(f => f.ProjectId == p.Id).Select(f => new PortfolioPhoto(f.FileId, f.Caption)).ToList())).ToList();
    }

    public async Task<int> CountProjectsAsync(Guid providerId, CancellationToken ct)
    {
        // Locks the professional's row so two projects added at once cannot pass the limit together. The lock is its own
        // statement: a statement that waits for a lock still counts the rows as they were before it waited.
        await QueryAsync<Guid>("SELECT id FROM providers WHERE id = @Id FOR UPDATE", new { Id = providerId }, ct).ConfigureAwait(false);
        return (await QueryAsync<int>("SELECT count(*)::int FROM portfolio_projects WHERE provider_id = @Id", new { Id = providerId }, ct)
            .ConfigureAwait(false))[0];
    }

    public async Task<bool> ServiceExistsAsync(Guid categoryId, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM categories WHERE id = @Id AND is_active)", new { Id = categoryId }, ct)
            .ConfigureAwait(false))[0];

    public Task CreateAsync(Guid id, Guid providerId, PortfolioProjectInput input, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO portfolio_projects (id, provider_id, category_id, title, description, place, work_year, status, created_at, updated_at)
            VALUES (@Id, @ProviderId, @CategoryId, @Title, @Description, @Place, @Year, 'published', @Now, @Now)
            """, new { Id = id, ProviderId = providerId, input.CategoryId, input.Title, input.Description, input.Place, Year = (short?)input.Year, Now = now },
            ct);

    public Task UpdateAsync(Guid projectId, PortfolioProjectInput input, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE portfolio_projects
            SET category_id = @CategoryId, title = @Title, description = @Description, place = @Place, work_year = @Year, version = version + 1
            WHERE id = @Id
            """, new { Id = projectId, input.CategoryId, input.Title, input.Description, input.Place, Year = (short?)input.Year }, ct);

    public async Task<IReadOnlyList<string>> DeleteAsync(Guid projectId, DateTimeOffset now, CancellationToken ct)
    {
        // The file rows stay as a record (status deleted); the stored files are removed by the caller.
        var keys = await QueryAsync<string>("""
            UPDATE files f SET status = 'deleted', deleted_at = @Now
            FROM work_photos w WHERE w.project_id = @Id AND f.id = w.file_id AND f.status = 'uploaded'
            RETURNING f.storage_key
            """, new { Id = projectId, Now = now }, ct).ConfigureAwait(false);
        await ExecuteAsync("DELETE FROM portfolio_projects WHERE id = @Id", new { Id = projectId }, ct).ConfigureAwait(false); // photos cascade
        return keys;
    }

    public async Task<PortfolioProjectState?> LockAsync(Guid projectId, CancellationToken ct)
    {
        // Lock first, then read, so the photo count includes a photo added while waiting for the lock.
        await QueryAsync<Guid>("SELECT id FROM portfolio_projects WHERE id = @Id FOR UPDATE", new { Id = projectId }, ct).ConfigureAwait(false);
        return (await QueryAsync<StateRow>("""
            SELECT pp.id AS Id, pp.provider_id AS ProviderId, p.user_id AS OwnerUserId, pp.title AS Title, pp.status AS Status,
                   pp.hidden_reason AS HiddenReason, (SELECT count(*)::int FROM work_photos w WHERE w.project_id = pp.id) AS PhotoCount
            FROM portfolio_projects pp JOIN providers p ON p.id = pp.provider_id
            WHERE pp.id = @Id
            """, new { Id = projectId }, ct).ConfigureAwait(false))
        .Select(r => new PortfolioProjectState(r.Id, r.ProviderId, r.OwnerUserId, r.Title, r.Status, r.HiddenReason, r.PhotoCount)).FirstOrDefault();
    }

    public Task AddPhotoAsync(Guid projectId, Guid providerId, Guid ownerUserId, string storageKey, string contentType, long sizeBytes, string? caption,
        DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO files (id, owner_user_id, purpose, storage_key, content_type, size_bytes, status, uploaded_at)
            VALUES (@FileId, @UserId, 'work_photo', @Key, @ContentType, @Size, 'uploaded', @Now);
            INSERT INTO work_photos (id, provider_id, category_id, file_id, caption, sort_order, created_at, project_id)
            SELECT @PhotoId, @ProviderId, pp.category_id, @FileId, @Caption,
                   COALESCE((SELECT max(sort_order) + 1 FROM work_photos WHERE project_id = @ProjectId), 0), @Now, @ProjectId
            FROM portfolio_projects pp WHERE pp.id = @ProjectId;
            """, new
        {
            FileId = Guid.CreateVersion7(now),
            PhotoId = Guid.CreateVersion7(now),
            UserId = ownerUserId,
            Key = storageKey,
            ContentType = contentType,
            Size = sizeBytes,
            ProviderId = providerId,
            ProjectId = projectId,
            Caption = caption,
            Now = now,
        }, ct);

    public async Task<string?> RemovePhotoAsync(Guid projectId, Guid fileId, DateTimeOffset now, CancellationToken ct) =>
        (await QueryAsync<string>("""
            WITH photo AS (DELETE FROM work_photos WHERE project_id = @ProjectId AND file_id = @FileId RETURNING file_id)
            UPDATE files f SET status = 'deleted', deleted_at = @Now FROM photo p WHERE f.id = p.file_id RETURNING f.storage_key
            """, new { ProjectId = projectId, FileId = fileId, Now = now }, ct).ConfigureAwait(false)).FirstOrDefault();

    public Task HideAsync(Guid projectId, string reason, Guid adminId, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE portfolio_projects
            SET status = 'hidden', hidden_reason = @Reason, hidden_by = @AdminId, hidden_at = @Now, version = version + 1
            WHERE id = @Id
            """, new { Id = projectId, Reason = reason, AdminId = adminId, Now = now }, ct);

    public Task RestoreAsync(Guid projectId, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE portfolio_projects
            SET status = 'published', hidden_reason = NULL, hidden_by = NULL, hidden_at = NULL, version = version + 1
            WHERE id = @Id
            """, new { Id = projectId }, ct);

    public async Task<(string StorageKey, string ContentType, bool Public, Guid OwnerUserId)?> GetPhotoAsync(Guid providerId, Guid fileId,
        CancellationToken ct)
    {
        var rows = await QueryAsync<FileRow>("""
            SELECT f.storage_key AS StorageKey, f.content_type AS ContentType, p.user_id AS OwnerUserId,
                   (pp.status = 'published' AND p.status = 'approved' AND p.deleted_at IS NULL) AS Public
            FROM work_photos w
            JOIN files f ON f.id = w.file_id AND f.status = 'uploaded'
            JOIN portfolio_projects pp ON pp.id = w.project_id
            JOIN providers p ON p.id = pp.provider_id
            WHERE w.file_id = @FileId AND pp.provider_id = @ProviderId
            """, new { ProviderId = providerId, FileId = fileId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].StorageKey, rows[0].ContentType, rows[0].Public, rows[0].OwnerUserId);
    }

    public async Task<PublicProviderProfile?> GetPublicProfileAsync(Guid providerId, CancellationToken ct)
    {
        var rows = await QueryAsync<ProfileRow>("""
            SELECT p.id AS Id, COALESCE(u.display_name, '') AS DisplayName, p.business_name AS BusinessName,
                   p.profile_photo_file_id AS PhotoId, p.bio AS Bio, p.experience_years AS ExperienceYears,
                   COALESCE((SELECT array_agg(l.locale ORDER BY l.locale) FROM provider_languages l WHERE l.provider_id = p.id), '{}') AS Languages,
                   en.name AS CityNameEn, COALESCE(hi.name, en.name) AS CityNameHi,
                   p.rating_avg AS RatingAvg, p.rating_count AS RatingCount, p.completed_jobs_count AS CompletedJobsCount,
                   p.pm_vishwakarma_verified_at IS NOT NULL AS PmVishwakarma, p.is_available AS TakingBookings,
                   p.account_type AS AccountType, p.team_size_band AS TeamSizeBand,
                   p.visit_fee_paise AS VisitFeePaise, p.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise
            FROM providers p
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            LEFT JOIN region_translations en ON en.region_id = p.base_region_id AND en.locale = 'en'
            LEFT JOIN region_translations hi ON hi.region_id = p.base_region_id AND hi.locale = 'hi'
            WHERE p.id = @Id AND p.status = 'approved' AND p.deleted_at IS NULL
            """, new { Id = providerId }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;

        // Active services of active trades; customers book them from the page (the booking checks their city).
        var services = (await QueryAsync<ServiceRow>("""
            SELECT ps.id AS ProviderServiceId, c.id AS CategoryId, COALESCE(en.name, c.slug) AS NameEn,
                   COALESCE(hi.name, en.name, c.slug) AS NameHi, ps.pricing_type AS PricingType, ps.price_min_paise AS PriceMinPaise,
                   ps.price_max_paise AS PriceMaxPaise, ps.unit AS Unit
            FROM provider_services ps
            JOIN categories c ON c.id = ps.category_id AND c.is_active
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE ps.provider_id = @Id AND ps.is_active
              AND NOT EXISTS (SELECT 1 FROM categories t WHERE t.id = c.parent_id AND NOT t.is_active)
            ORDER BY en.name
            """, new { Id = providerId }, ct).ConfigureAwait(false))
            .Select(s => new PublicProviderService(s.ProviderServiceId, s.CategoryId, s.NameEn, s.NameHi, s.PricingType, s.PriceMinPaise,
                s.PriceMaxPaise, s.Unit)).ToList();

        var r = rows[0];
        return new PublicProviderProfile(r.Id, r.DisplayName, r.BusinessName, r.PhotoId, r.Bio, r.ExperienceYears, r.Languages, r.CityNameEn,
            r.CityNameHi, r.RatingAvg, r.RatingCount, r.CompletedJobsCount, r.PmVishwakarma, r.TakingBookings, services, [],
            r.AccountType, r.TeamSizeBand, r.VisitFeePaise, r.VisitFeeWaivedAbovePaise);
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

    private sealed class ProjectRow
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = "";
        public Guid? CategoryId { get; set; }
        public string? CategoryNameEn { get; set; }
        public string? CategoryNameHi { get; set; }
        public string? Description { get; set; }
        public string? Place { get; set; }
        public int? Year { get; set; }
        public string Status { get; set; } = "";
        public string? HiddenReason { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    private sealed class PhotoRow
    {
        public Guid ProjectId { get; set; }
        public Guid FileId { get; set; }
        public string? Caption { get; set; }
    }

    private sealed class StateRow
    {
        public Guid Id { get; set; }
        public Guid ProviderId { get; set; }
        public Guid OwnerUserId { get; set; }
        public string Title { get; set; } = "";
        public string Status { get; set; } = "";
        public string? HiddenReason { get; set; }
        public int PhotoCount { get; set; }
    }

    private sealed class FileRow
    {
        public string StorageKey { get; set; } = "";
        public string ContentType { get; set; } = "";
        public Guid OwnerUserId { get; set; }
        public bool Public { get; set; }
    }

    private sealed class ProfileRow
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; } = "";
        public string? BusinessName { get; set; }
        public Guid? PhotoId { get; set; }
        public string? Bio { get; set; }
        public int? ExperienceYears { get; set; }
        public string[] Languages { get; set; } = [];
        public string? CityNameEn { get; set; }
        public string? CityNameHi { get; set; }
        public decimal RatingAvg { get; set; }
        public int RatingCount { get; set; }
        public int CompletedJobsCount { get; set; }
        public bool PmVishwakarma { get; set; }
        public bool TakingBookings { get; set; }
        public string AccountType { get; set; } = "individual";
        public string? TeamSizeBand { get; set; }
        public long? VisitFeePaise { get; set; }
        public long? VisitFeeWaivedAbovePaise { get; set; }
    }

    private sealed class ServiceRow
    {
        public Guid ProviderServiceId { get; set; }
        public Guid CategoryId { get; set; }
        public string NameEn { get; set; } = "";
        public string NameHi { get; set; } = "";
        public string PricingType { get; set; } = "";
        public long? PriceMinPaise { get; set; }
        public long? PriceMaxPaise { get; set; }
        public string? Unit { get; set; }
    }
}
