namespace VishwakarmaKaushal.Application.Providers.Abstractions;

public interface IProviderPanelStore
{
    Task<ProviderWorkCounts> GetWorkCountsAsync(Guid providerId, Guid userId, DateTimeOffset now, CancellationToken ct);

    Task SetAvailabilityAsync(Guid providerId, bool isAvailable, CancellationToken ct);
}
