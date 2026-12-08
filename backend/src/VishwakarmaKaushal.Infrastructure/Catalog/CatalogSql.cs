namespace VishwakarmaKaushal.Infrastructure.Catalog;

/// <summary>SQL shared by every query that asks "is this service offered in this city?".</summary>
internal static class CatalogSql
{
    /// <summary>
    /// Condition: the service aliased <paramref name="service"/> is offered in the city aliased <paramref name="city"/>.
    /// The city offers every service (service_scope 'all'), or lists the service or its trade in region_categories.
    /// Whether the service and its trade are active is checked by the caller.
    /// </summary>
    public static string ServiceOfferedIn(string service, string city) => $"""
        ({city}.service_scope = 'all'
         OR EXISTS (SELECT 1 FROM region_categories rc
                    WHERE rc.region_id = {city}.id AND rc.category_id IN ({service}.id, {service}.parent_id)))
        """;
}
