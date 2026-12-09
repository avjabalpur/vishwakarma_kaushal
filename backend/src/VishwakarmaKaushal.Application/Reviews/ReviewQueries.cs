using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Reviews;

public sealed class ReviewQueries(IReviewRepository reviews)
{
    /// <summary>What customers said about an approved professional (published reviews, newest first).</summary>
    public async Task<Result<PagedResult<ProviderReview>>> ListForProviderAsync(Guid providerId, int? page, CancellationToken ct)
    {
        var result = await reviews.ListForProviderAsync(providerId, new PageRequest(page, 10), ct).ConfigureAwait(false);
        return result is null ? ReviewErrors.NotFound : result;
    }

    /// <summary>Admin list. Status: published or hidden; author: customer or provider; anything else means all.</summary>
    public Task<PagedResult<AdminReview>> ListForAdminAsync(string? status, string? author, int? page, CancellationToken ct) =>
        reviews.ListForAdminAsync(
            status is not null && ReviewStatuses.All.Contains(status) ? status : null,
            author is not null && ReviewAuthors.All.Contains(author) ? author : null,
            new PageRequest(page, 20),
            ct);
}
