using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Application.Verification;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Providers;

public sealed class VerificationReviewRepository(DbSession session) : IVerificationReviewRepository
{
    private static readonly Dictionary<string, string> QueueColumns = new()
    {
        ["submittedAt"] = "a.submitted_at",
        ["createdAt"] = "a.created_at",
        ["name"] = "lower(u.display_name)",
    };

    public async Task<PagedResult<ApplicationQueueItem>> GetQueueAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        // Default view: applications waiting for a decision, oldest first.
        var rows = await QueryAsync<QueueRow>($$"""
            SELECT a.id AS Id, a.provider_id AS ProviderId, COALESCE(u.display_name, '') AS DisplayName, u.phone_e164 AS PhoneE164,
                   a.status AS Status, a.submitted_at AS SubmittedAt,
                   (SELECT count(*)::int FROM verification_documents d WHERE d.application_id = a.id AND d.removed_at IS NULL) AS DocumentCount,
                   en.name AS CityNameEn, COALESCE(hi.name, en.name) AS CityNameHi,
                   count(*) OVER () AS TotalCount
            FROM verification_applications a
            JOIN providers p ON p.id = a.provider_id
            JOIN users u ON u.id = p.user_id
            LEFT JOIN region_translations en ON en.region_id = p.base_region_id AND en.locale = 'en'
            LEFT JOIN region_translations hi ON hi.region_id = p.base_region_id AND hi.locale = 'hi'
            WHERE ((@Status::text IS NULL AND a.status IN ('submitted', 'under_review')) OR a.status = @Status)
              AND (@Search::text IS NULL OR u.display_name ILIKE @Search OR u.phone_e164 LIKE @Search OR u.phone_e164 LIKE @Digits)
            ORDER BY {{SqlSort.OrderBy(list.Sort, QueueColumns, "a.submitted_at NULLS LAST, a.created_at, a.id", "a.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { Status = status, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), page.Skip, Take = page.PageSize }, ct).ConfigureAwait(false);
        var items = rows.Select(r => new ApplicationQueueItem(r.Id, r.ProviderId, r.DisplayName, r.PhoneE164, r.Status,
            DbTime.ToOffset(r.SubmittedAt), r.DocumentCount, r.CityNameEn, r.CityNameHi)).ToList();
        return new PagedResult<ApplicationQueueItem>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    public async Task<(ApplicationDto Application, Guid ProviderId, Guid UserId, string PhoneE164)?> GetApplicationAsync(Guid applicationId, CancellationToken ct)
    {
        var rows = await QueryAsync<ApplicationRow>("""
            SELECT a.id AS Id, a.status AS Status, a.submitted_at AS SubmittedAt, a.decided_at AS DecidedAt, a.decision_reason AS DecisionReason,
                   a.provider_id AS ProviderId, p.user_id AS UserId, u.phone_e164 AS PhoneE164
            FROM verification_applications a
            JOIN providers p ON p.id = a.provider_id
            JOIN users u ON u.id = p.user_id
            WHERE a.id = @Id
            """, new { Id = applicationId }, ct).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return (new ApplicationDto(r.Id, r.Status, DbTime.ToOffset(r.SubmittedAt), DbTime.ToOffset(r.DecidedAt), r.DecisionReason),
            r.ProviderId, r.UserId, r.PhoneE164);
    }

    public async Task<IReadOnlyList<ApplicationEventDto>> GetEventsAsync(Guid applicationId, CancellationToken ct) =>
        (await QueryAsync<EventRow>("""
            SELECT e.from_status AS FromStatus, e.to_status AS ToStatus, u.phone_e164 AS ActorPhone, e.note AS Note, e.created_at AS CreatedAt
            FROM verification_application_events e
            LEFT JOIN users u ON u.id = e.actor_user_id
            WHERE e.application_id = @Id
            ORDER BY e.created_at
            """, new { Id = applicationId }, ct).ConfigureAwait(false))
        .Select(e => new ApplicationEventDto(e.FromStatus, e.ToStatus, e.ActorPhone, e.Note, DbTime.ToOffset(e.CreatedAt))).ToList();

    public async Task ApproveProviderAsync(Guid providerId, DateTimeOffset now, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE providers SET status = 'approved', approved_at = COALESCE(approved_at, @Now), version = version + 1
            WHERE id = @Id AND status = 'onboarding'
            """, new { Id = providerId, Now = now }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    public async Task<bool> HasJoiningFeeRecordAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM provider_joining_fees WHERE provider_id = @Id)", new { Id = providerId }, ct)
            .ConfigureAwait(false))[0];

    public async Task<IReadOnlyList<EarlierDocumentDto>> GetEarlierDocumentsAsync(Guid applicationId, CancellationToken ct) =>
        (await QueryAsync<EarlierDocumentRow>("""
            SELECT d.id AS Id, COALESCE(en.name, e.code) AS NameEn, COALESCE(hi.name, en.name, e.code) AS NameHi,
                   d.created_at AS UploadedAt, d.removed_at AS RemovedAt
            FROM verification_documents d
            JOIN evidence_types e ON e.id = d.evidence_type_id
            JOIN files f ON f.id = d.file_id
            LEFT JOIN evidence_type_translations en ON en.evidence_type_id = e.id AND en.locale = 'en'
            LEFT JOIN evidence_type_translations hi ON hi.evidence_type_id = e.id AND hi.locale = 'hi'
            WHERE d.application_id = @Id AND d.removed_at IS NOT NULL AND f.status = 'uploaded'
            ORDER BY e.sort_order, d.removed_at DESC
            """, new { Id = applicationId }, ct).ConfigureAwait(false))
        .Select(r => new EarlierDocumentDto(r.Id, r.NameEn, r.NameHi, DbTime.ToOffset(r.UploadedAt), DbTime.ToOffset(r.RemovedAt))).ToList();

    public async Task<(string StorageKey, string ContentType, Guid ApplicationId)?> GetDocumentFileAsync(Guid documentId, CancellationToken ct)
    {
        var rows = await QueryAsync<FileRow>("""
            SELECT f.storage_key AS StorageKey, f.content_type AS ContentType, d.application_id AS ApplicationId
            FROM verification_documents d JOIN files f ON f.id = d.file_id
            WHERE d.id = @Id AND f.status = 'uploaded'
            """, new { Id = documentId }, ct).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].StorageKey, rows[0].ContentType, rows[0].ApplicationId);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct)).ConfigureAwait(false)).AsList();
    }

    private sealed class EarlierDocumentRow
    {
        public Guid Id { get; set; }
        public string NameEn { get; set; } = "";
        public string NameHi { get; set; } = "";
        public DateTime UploadedAt { get; set; }
        public DateTime RemovedAt { get; set; }
    }

    private sealed class QueueRow
    {
        public Guid Id { get; set; }
        public Guid ProviderId { get; set; }
        public string DisplayName { get; set; } = "";
        public string PhoneE164 { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime? SubmittedAt { get; set; }
        public int DocumentCount { get; set; }
        public string? CityNameEn { get; set; }
        public string? CityNameHi { get; set; }
        public long TotalCount { get; set; }
    }

    private sealed class ApplicationRow
    {
        public Guid Id { get; set; }
        public string Status { get; set; } = "";
        public DateTime? SubmittedAt { get; set; }
        public DateTime? DecidedAt { get; set; }
        public string? DecisionReason { get; set; }
        public Guid ProviderId { get; set; }
        public Guid UserId { get; set; }
        public string PhoneE164 { get; set; } = "";
    }

    private sealed class EventRow
    {
        public string? FromStatus { get; set; }
        public string ToStatus { get; set; } = "";
        public string? ActorPhone { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    private sealed class FileRow
    {
        public string StorageKey { get; set; } = "";
        public string ContentType { get; set; } = "";
        public Guid ApplicationId { get; set; }
    }
}
