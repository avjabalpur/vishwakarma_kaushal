using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Application.Announcements;

public sealed class AnnouncementQueries(IAnnouncementRepository repository, IClock clock)
{
    /// <summary>
    /// Announcements running now on a surface ("site" or "provider"), without a city or for <paramref name="regionId"/>,
    /// highest priority first. The website picks guests or customers from these itself.
    /// </summary>
    public Task<IReadOnlyList<PublicAnnouncement>> GetActiveAsync(string? surface, Guid? regionId, CancellationToken ct) =>
        repository.GetActiveAsync(AnnouncementSurfaces.AudiencesFor(surface), regionId, clock.UtcNow, ct);

    /// <summary>Every announcement, also scheduled, ended and switched off ones (admin page).</summary>
    public Task<IReadOnlyList<AdminAnnouncement>> ListAsync(CancellationToken ct) => repository.ListAsync(ct);
}
