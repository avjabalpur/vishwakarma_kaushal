namespace VishwakarmaKaushal.Application.Common;

/// <summary>A list's sort: one of the fields its <see cref="SortSpec"/> allows, and the direction.</summary>
public sealed record SortRequest(string Field, bool Descending);

/// <summary>What to show of a list: search text (trimmed, at most 100 characters) and the sort; null means none / the list's own order.</summary>
public sealed record ListQuery(string? Search, SortRequest? Sort)
{
    public static readonly ListQuery None = new(null, null);
}

/// <summary>
/// The fields a list can be sorted by. Requests name a field (<c>sort</c>) and a direction (<c>dir</c>: asc or desc); a
/// field the list does not allow is ignored, so only these names ever reach a repository, which maps each to a fixed column.
/// </summary>
public sealed class SortSpec(params string[] fields)
{
    public IReadOnlyList<string> Fields { get; } = fields;

    /// <summary>The search and sort to apply; unknown sort fields fall back to the list's own order.</summary>
    public ListQuery Query(string? search, string? sort, string? dir)
    {
        var text = search?.Trim();
        var field = sort is null ? null : Fields.FirstOrDefault(f => string.Equals(f, sort, StringComparison.OrdinalIgnoreCase));
        return new ListQuery(
            string.IsNullOrEmpty(text) ? null : text[..Math.Min(text.Length, 100)],
            field is null ? null : new SortRequest(field, string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase)));
    }
}

/// <summary>The sortable fields of each list (the <c>sort</c> values the API accepts).</summary>
public static class ListSorts
{
    public static readonly SortSpec Users = new("createdAt", "name", "phone", "lastLogin");
    public static readonly SortSpec Providers = new("createdAt", "name", "approvedAt", "city");
    public static readonly SortSpec Bookings = new("scheduled", "createdAt", "total", "code");
    public static readonly SortSpec Audit = new("occurredAt", "action");
    public static readonly SortSpec Requests = new("createdAt", "decidedAt", "name");
    public static readonly SortSpec Applications = new("submittedAt", "createdAt", "name");
    public static readonly SortSpec Complaints = new("createdAt", "resolvedAt", "code");
    public static readonly SortSpec Feedback = new("createdAt", "repliedAt");
    public static readonly SortSpec Reviews = new("createdAt", "rating");
    public static readonly SortSpec Referrals = new("createdAt", "qualifiedAt");

    /// <summary>A customer's or professional's own bookings.</summary>
    public static readonly SortSpec MyBookings = new("scheduled", "createdAt", "total", "code");

    /// <summary>The signed-in person's own feedback.</summary>
    public static readonly SortSpec MyFeedback = new("createdAt", "repliedAt");

    /// <summary>Public professional search results.</summary>
    public static readonly SortSpec ProviderResults = new("rating", "price", "distance", "experience", "jobs");

    /// <summary>A professional's ledger with the platform.</summary>
    public static readonly SortSpec Ledger = new("createdAt", "amount");

    /// <summary>Professionals' commission balances (admin).</summary>
    public static readonly SortSpec CommissionBalances = new("balance", "overdue", "name", "blockedAt");

    /// <summary>A professional's public reviews (sort only).</summary>
    public static readonly SortSpec PublicReviews = new("createdAt", "rating");
}
