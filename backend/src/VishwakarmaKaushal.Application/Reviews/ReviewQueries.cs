using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Reviews;

public sealed class ReviewQueries(IReviewRepository reviews)
{
    /// <summary>What customers said about an approved professional (published reviews, newest first).</summary>
    public async Task<Result<PagedResult<ProviderReview>>> ListForProviderAsync(Guid providerId, SortRequest? sort, PageRequest page,
        CancellationToken ct)
    {
        var result = await reviews.ListForProviderAsync(providerId, sort, page, ct).ConfigureAwait(false);
        return result is null ? ReviewErrors.NotFound : result;
    }

    /// <summary>Admin list. Status: published or hidden; author: customer or provider; anything else means all.</summary>
    public Task<PagedResult<AdminReview>> ListForAdminAsync(string? status, string? author, ListQuery list, PageRequest page, CancellationToken ct) =>
        reviews.ListForAdminAsync(
            status is not null && ReviewStatuses.All.Contains(status) ? status : null,
            author is not null && ReviewAuthors.All.Contains(author) ? author : null,
            list,
            page,
            ct);
}
