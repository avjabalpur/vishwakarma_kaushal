using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Announcements;

/// <summary>Who sees an announcement and where (see migration 0020).</summary>
public static class AnnouncementAudiences
{
    public const string Everyone = "everyone";
    public const string Guests = "guests";
    public const string Customers = "customers";
    public const string Providers = "providers";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Everyone, Guests, Customers, Providers };
}

public static class AnnouncementTones
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { "info", "offer", "warning" };
}

/// <summary>Where announcements are shown: the website ("site") or the professional panel ("provider").</summary>
public static class AnnouncementSurfaces
{
    public const string Site = "site";
    public const string Provider = "provider";

    /// <summary>The audiences shown on a surface. The website decides between guests and customers itself.</summary>
    public static string[] AudiencesFor(string? surface) =>
        string.Equals(surface, Provider, StringComparison.OrdinalIgnoreCase)
            ? [AnnouncementAudiences.Everyone, AnnouncementAudiences.Providers]
            : [AnnouncementAudiences.Everyone, AnnouncementAudiences.Guests, AnnouncementAudiences.Customers];
}

/// <summary>An announcement as the apps show it. Hindi fields fall back to English.</summary>
public sealed record PublicAnnouncement(
    Guid Id,
    string TitleEn,
    string TitleHi,
    string? BodyEn,
    string? BodyHi,
    string? LinkPath,
    string? LinkLabelEn,
    string? LinkLabelHi,
    string Tone,
    string Audience,
    int Priority,
    bool IsDismissible);

/// <summary>An announcement for the admin page, with the raw Hindi fields (null when not entered).</summary>
public sealed record AdminAnnouncement(
    Guid Id,
    string TitleEn,
    string? TitleHi,
    string? BodyEn,
    string? BodyHi,
    string? LinkPath,
    string? LinkLabelEn,
    string? LinkLabelHi,
    string Tone,
    string Audience,
    Guid? RegionId,
    string? RegionNameEn,
    string? RegionNameHi,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    int Priority,
    bool IsDismissible,
    bool IsActive,
    DateTimeOffset UpdatedAt,
    string? UpdatedByName);

/// <summary>Create and update send every field (the form always has them all).</summary>
public sealed record AnnouncementInput(
    string? TitleEn,
    string? TitleHi,
    string? BodyEn,
    string? BodyHi,
    string? LinkPath,
    string? LinkLabelEn,
    string? LinkLabelHi,
    string? Tone,
    string? Audience,
    Guid? RegionId,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    int? Priority,
    bool? IsDismissible,
    bool? IsActive);

public static class AnnouncementErrors
{
    public static readonly Error NotFound = Error.NotFound("announcements.not_found", "Announcement not found.");

    public static readonly Error Invalid = Error.Validation(
        "announcements.invalid",
        "Enter an English title (max 120 characters) and texts up to 500 characters; the link must be a page of this site "
        + "(starting with /) and needs it before a link label; the end must be after the start; priority 0-100.");

    public static readonly Error UnknownCity = Error.Validation("announcements.unknown_city", "Choose a city from the list.");
}

/// <summary>Data access for announcements (Dapper in Infrastructure).</summary>
public interface IAnnouncementRepository
{
    /// <summary>Active now, for one of the audiences, without a city or for <paramref name="regionId"/>; highest priority first.</summary>
    Task<IReadOnlyList<PublicAnnouncement>> GetActiveAsync(IReadOnlyCollection<string> audiences, Guid? regionId, DateTimeOffset now,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminAnnouncement>> ListAsync(CancellationToken cancellationToken);

    Task<AdminAnnouncement?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> CityExistsAsync(Guid regionId, CancellationToken cancellationToken);

    Task CreateAsync(Guid id, AnnouncementInput input, Guid adminId, CancellationToken cancellationToken);

    Task UpdateAsync(Guid id, AnnouncementInput input, Guid adminId, CancellationToken cancellationToken);
}
