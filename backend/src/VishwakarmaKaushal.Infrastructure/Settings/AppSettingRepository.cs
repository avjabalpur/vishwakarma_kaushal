using System.Text.Json;
using Dapper;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Settings;

public sealed class AppSettingRepository(DbSession session) : IAppSettingRepository
{
    private const string Select = """
        SELECT s.id AS Id, s.key AS Key, s.group_code AS GroupCode, s.value_type AS ValueType,
               s.value::text AS Value, s.default_value::text AS DefaultValue,
               s.min_value AS MinValue, s.max_value AS MaxValue, s.max_length AS MaxLength,
               s.is_public AS IsPublic, s.sort_order AS SortOrder, s.version AS Version,
               COALESCE(en.label, s.key) AS LabelEn, COALESCE(hi.label, en.label, s.key) AS LabelHi,
               en.description AS DescriptionEn, COALESCE(hi.description, en.description) AS DescriptionHi,
               s.updated_at AS UpdatedAt, COALESCE(u.display_name, u.phone_e164) AS UpdatedByName
        FROM app_settings s
        LEFT JOIN app_setting_translations en ON en.setting_id = s.id AND en.locale = 'en'
        LEFT JOIN app_setting_translations hi ON hi.setting_id = s.id AND hi.locale = 'hi'
        LEFT JOIN users u ON u.id = s.updated_by
        """;

    public async Task<IReadOnlyList<AppSettingDto>> ListAsync(CancellationToken cancellationToken) =>
        (await QueryAsync<Row>(Select + " ORDER BY s.group_code, s.sort_order, s.key", new { }, cancellationToken).ConfigureAwait(false))
        .Select(r => r.ToDto()).ToList();

    public async Task<AppSettingDto?> GetAsync(string key, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<Row>(Select + " WHERE s.key = @Key", new { Key = key }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0].ToDto();
    }

    public async Task<bool> UpdateValueAsync(Guid id, string valueJson, int expectedVersion, Guid updatedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var updated = await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE app_settings
            SET value = @Value::jsonb, version = version + 1, updated_by = @UpdatedBy, updated_at = @Now
            WHERE id = @Id AND version = @Version
            """, new { Id = id, Value = valueJson, Version = expectedVersion, UpdatedBy = updatedBy, Now = now },
            session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
        return updated == 1;
    }

    public async Task<IReadOnlyList<AppSettingValue>> GetValuesAsync(CancellationToken cancellationToken) =>
        await QueryAsync<AppSettingValue>("SELECT key AS Key, value::text AS ValueJson, is_public AS IsPublic FROM app_settings",
            new { }, cancellationToken).ConfigureAwait(false);

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false)).AsList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }

        public string Key { get; set; } = "";

        public string GroupCode { get; set; } = "";

        public string ValueType { get; set; } = "";

        public string Value { get; set; } = "null";

        public string DefaultValue { get; set; } = "null";

        public long? MinValue { get; set; }

        public long? MaxValue { get; set; }

        public int? MaxLength { get; set; }

        public bool IsPublic { get; set; }

        public short SortOrder { get; set; }

        public int Version { get; set; }

        public string LabelEn { get; set; } = "";

        public string LabelHi { get; set; } = "";

        public string? DescriptionEn { get; set; }

        public string? DescriptionHi { get; set; }

        public DateTime UpdatedAt { get; set; }

        public string? UpdatedByName { get; set; }

        public AppSettingDto ToDto() => new(Id, Key, GroupCode, ValueType,
            JsonSerializer.Deserialize<JsonElement>(Value), JsonSerializer.Deserialize<JsonElement>(DefaultValue),
            MinValue, MaxValue, MaxLength, IsPublic, SortOrder, Version, LabelEn, LabelHi, DescriptionEn, DescriptionHi,
            DbTime.ToOffset(UpdatedAt), UpdatedByName);
    }
}
