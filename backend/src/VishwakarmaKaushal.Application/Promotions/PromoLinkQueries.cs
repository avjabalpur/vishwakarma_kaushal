using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Promotions;

public sealed class PromoLinkQueries(IPromoLinkRepository repository, IClock clock)
{
    /// <summary>Every QR code with total scans, scans in the last 30 days and the last scan day (admin page).</summary>
    public Task<IReadOnlyList<AdminPromoLink>> ListAsync(CancellationToken ct) => repository.ListAsync(clock.UtcNow, ct);

    /// <summary>Scans per day for the last 30 days.</summary>
    public async Task<Result<PromoLinkDay[]>> GetDailyScansAsync(Guid id, CancellationToken ct)
    {
        if (await repository.GetAsync(id, clock.UtcNow, ct).ConfigureAwait(false) is null) return PromoLinkErrors.NotFound;
        var days = await repository.GetDailyScansAsync(id, 30, clock.UtcNow, ct).ConfigureAwait(false);
        return days.ToArray();
    }
}
