using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Infrastructure.Common;

/// <summary>Builds ORDER BY and search patterns for list queries. Only fixed column expressions are written into SQL.</summary>
internal static class SqlSort
{
    /// <summary>
    /// The ORDER BY expression: the list's own order when no sort is asked for, else the mapped column, the direction and a tie
    /// breaker (so pages never overlap). Every field a <see cref="SortSpec"/> allows must be in <paramref name="columns"/>.
    /// </summary>
    public static string OrderBy(SortRequest? sort, IReadOnlyDictionary<string, string> columns, string defaultOrder, string tieBreaker)
    {
        if (sort is null) return defaultOrder;
        if (!columns.TryGetValue(sort.Field, out var column))
            throw new ArgumentOutOfRangeException(nameof(sort), sort.Field, "The list has no column for this sort field.");
        return $"{column} {(sort.Descending ? "DESC NULLS LAST" : "ASC NULLS LAST")}, {tieBreaker}";
    }

    /// <summary>A LIKE / ILIKE pattern matching the text anywhere (its % and _ taken literally), or null for no search.</summary>
    public static string? Contains(string? search) =>
        search is null
            ? null
            : "%" + search.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal) + "%";

    /// <summary>A LIKE pattern for the digits in the search (3 or more), so "98000 00203" finds +919800000203; else null.</summary>
    public static string? Digits(string? search)
    {
        var digits = search is null ? "" : new string(search.Where(char.IsAsciiDigit).ToArray());
        return digits.Length >= 3 ? "%" + digits + "%" : null;
    }
}
