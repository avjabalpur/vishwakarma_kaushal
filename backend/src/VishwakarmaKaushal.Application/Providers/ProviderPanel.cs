using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Providers;

/// <summary>Work counts shown on the provider's dashboard.</summary>
public sealed record ProviderWorkCounts(int ActiveServices, int NewLeads, int OpenQuotes, int UpcomingBookings, int UnreadNotifications);

public sealed record ProviderDashboard(ProviderProfileDto Profile, ProviderWorkCounts Counts);

/// <summary>The approved provider's own work area ("Vishwakarma Kaushal Professional"): dashboard and availability.</summary>
public sealed class ProviderPanel(IProviderRepository providers, IProviderPanelRepository panel, ICurrentUser currentUser, IClock clock)
{
    public async Task<Result<ProviderDashboard>> GetDashboardAsync(CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var profile = await providers.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        if (profile is null) return ProviderErrors.NotStarted;

        var counts = await panel.GetWorkCountsAsync(providerId.Value, currentUser.RequireUserId(), clock.UtcNow, ct).ConfigureAwait(false);
        return new ProviderDashboard(profile, counts);
    }

    /// <summary>Approved providers can pause new work (they stop appearing in search) and resume it.</summary>
    public async Task<Result> SetAvailabilityAsync(bool isAvailable, CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var profile = await providers.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        if (profile?.Status == "suspended") return ProviderErrors.Suspended;
        if (profile?.Status != "approved") return ProviderErrors.NotApproved;

        await panel.SetAvailabilityAsync(providerId.Value, isAvailable, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
