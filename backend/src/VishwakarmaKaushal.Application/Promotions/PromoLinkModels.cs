using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Promotions;

/// <summary>A QR code / short link for the admin page, with scan counts.</summary>
public sealed record AdminPromoLink(
    Guid Id,
    string Code,
    string Name,
    string TargetPath,
    bool IsActive,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    long TotalScans,
    long ScansLast30Days,
    DateOnly? LastScanOn,
    DateTimeOffset CreatedAt,
    string? UpdatedByName);

/// <summary>Scans on one day (Asia/Kolkata).</summary>
public sealed record PromoLinkDay(DateOnly Day, int Scans);

/// <summary>Where a scanned code sends the visitor now.</summary>
public sealed record PromoLinkTarget(string TargetPath);

/// <summary>Create and update send every field.</summary>
public sealed record PromoLinkInput(string? Name, string? TargetPath, bool? IsActive, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt);

public static class PromoLinkErrors
{
    public static readonly Error NotFound = Error.NotFound("promotions.not_found", "QR code not found.");

    /// <summary>Unknown, paused, not started or ended: the website sends the visitor to the homepage.</summary>
    public static readonly Error Unavailable = Error.NotFound("promotions.unavailable", "This QR code is not active.");

    public static readonly Error Invalid = Error.Validation(
        "promotions.invalid",
        "Enter a name (max 120 characters) and a page of this site starting with /; the end must be after the start.");
}

/// <summary>Data access for promotion QR codes (Dapper in Infrastructure).</summary>
public interface IPromoLinkRepository
{
    /// <summary>The target of an active code (switched on and within its dates), counting one scan for today; null otherwise.</summary>
    Task<string?> ScanAsync(string code, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminPromoLink>> ListAsync(DateTimeOffset now, CancellationToken cancellationToken);

    Task<AdminPromoLink?> GetAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Scans per day for the last <paramref name="days"/> days, days without scans included as 0.</summary>
    Task<IReadOnlyList<PromoLinkDay>> GetDailyScansAsync(Guid id, int days, DateTimeOffset now, CancellationToken cancellationToken);

    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken);

    Task CreateAsync(Guid id, string code, PromoLinkInput input, Guid adminId, CancellationToken cancellationToken);

    Task UpdateAsync(Guid id, PromoLinkInput input, Guid adminId, CancellationToken cancellationToken);
}
