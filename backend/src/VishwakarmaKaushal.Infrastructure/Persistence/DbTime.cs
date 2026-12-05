namespace VishwakarmaKaushal.Infrastructure.Persistence;

/// <summary>Npgsql reads timestamptz as UTC <see cref="DateTime"/>; the domain uses <see cref="DateTimeOffset"/>.</summary>
internal static class DbTime
{
    public static DateTimeOffset ToOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static DateTimeOffset? ToOffset(DateTime? value) =>
        value is null ? null : ToOffset(value.Value);
}
