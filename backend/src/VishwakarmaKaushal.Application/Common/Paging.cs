namespace VishwakarmaKaushal.Application.Common;

/// <summary>A page number (1-based) and size, made by <see cref="PaginationPolicy.Request"/>.</summary>
public sealed record PageRequest(int Page, int PageSize)
{
    public int Skip => (Page - 1) * PageSize;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount);

/// <summary>
/// How lists are paged (appsettings section <c>PaginationPolicy</c>): the page and page size used when a request gives
/// none, and the largest page size a request may ask for.
/// </summary>
public sealed class PaginationPolicy
{
    public const string SectionName = "PaginationPolicy";

    public int DefaultPage { get; set; } = 1;

    public int DefaultPageSize { get; set; } = 10;

    public int MaxPageSize { get; set; } = 50;

    /// <summary>
    /// The page to read: missing values come from the policy; the size is 1 to MaxPageSize and the page at least 1, and
    /// never so large that the number of rows to skip overflows.
    /// </summary>
    public PageRequest Request(int? page, int? pageSize)
    {
        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        return new PageRequest(Math.Clamp(page ?? DefaultPage, 1, int.MaxValue / size), size);
    }
}
