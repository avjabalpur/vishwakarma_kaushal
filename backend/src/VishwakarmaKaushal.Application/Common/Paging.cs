namespace VishwakarmaKaushal.Application.Common;

/// <summary>Page number (1-based) and size, clamped to safe values (max 50 per page).</summary>
public sealed record PageRequest
{
    public const int MaxPageSize = 50;

    public PageRequest(int? page, int? pageSize)
    {
        Page = Math.Max(1, page ?? 1);
        PageSize = Math.Clamp(pageSize ?? 20, 1, MaxPageSize);
    }

    public int Page { get; }

    public int PageSize { get; }

    public int Skip => (Page - 1) * PageSize;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, long TotalCount);
