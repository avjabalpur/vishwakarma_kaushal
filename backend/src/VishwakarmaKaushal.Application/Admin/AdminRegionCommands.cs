using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Create: all fields are required. Update: send only the fields to change.</summary>
public sealed record CityInput(Guid? StateId, string? NameEn, string? NameHi, double? Latitude, double? Longitude, int? ServiceRadiusKm,
    bool? HindiReviewed = null);

/// <summary>Where the platform operates: cities, their status and service area. Hindi counts as reviewed when an admin enters, changes or confirms it.</summary>
public sealed partial class AdminRegionCommands(IAdminWriteRepository repository, IAuditLog audit, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    public static readonly IReadOnlySet<string> Statuses = new HashSet<string>(StringComparer.Ordinal) { "hidden", "onboarding", "live" };

    /// <summary>Adds a city under a state. New cities start hidden.</summary>
    public async Task<Result<Guid>> CreateCityAsync(CityInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        if (input.StateId is not { } stateId || !await repository.StateExistsAsync(stateId, ct).ConfigureAwait(false))
        {
            return AdminErrors.InvalidCity;
        }

        var city = new AdminRegion(Guid.CreateVersion7(clock.UtcNow), stateId, "city", SlugOf(input.NameEn), input.NameEn?.Trim() ?? "",
            input.NameHi?.Trim() ?? "", HindiReviewed: true, input.Latitude, input.Longitude, "hidden", input.ServiceRadiusKm ?? 25, 0, 0);
        if (!IsValid(city))
        {
            return AdminErrors.InvalidCity;
        }

        if (await repository.CitySlugExistsAsync(stateId, city.Slug, ct).ConfigureAwait(false))
        {
            return AdminErrors.CityExists;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CreateCityAsync(city, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "region.created", "region", city.Id,
            new { city.NameEn, city.NameHi, city.Latitude, city.Longitude, city.ServiceRadiusKm }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return city.Id;
    }

    /// <summary>Changes names, centre point or service radius. The slug (used in URLs) never changes.</summary>
    public async Task<Result> UpdateCityAsync(Guid id, CityInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var existing = await repository.GetRegionAsync(id, ct).ConfigureAwait(false);
        if (existing is not { Kind: "city" })
        {
            return AdminErrors.RegionNotFound;
        }

        var updated = existing with
        {
            NameEn = input.NameEn?.Trim() ?? existing.NameEn,
            NameHi = input.NameHi?.Trim() ?? existing.NameHi,
            HindiReviewed = existing.HindiReviewed || input.HindiReviewed == true,
            Latitude = input.Latitude ?? existing.Latitude,
            Longitude = input.Longitude ?? existing.Longitude,
            ServiceRadiusKm = input.ServiceRadiusKm ?? existing.ServiceRadiusKm,
        };
        if (updated.NameHi != existing.NameHi) updated = updated with { HindiReviewed = true };
        if (!IsValid(updated))
        {
            return AdminErrors.InvalidCity;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpdateCityAsync(updated, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "region.updated", "region", id, new
        {
            Old = new { existing.NameEn, existing.NameHi, existing.Latitude, existing.Longitude, existing.ServiceRadiusKm, existing.HindiReviewed },
            New = new { updated.NameEn, updated.NameHi, updated.Latitude, updated.Longitude, updated.ServiceRadiusKm, updated.HindiReviewed },
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// hidden / onboarding / live. Moving a city down never touches its professionals or bookings; they only stop
    /// appearing to new customers (and, when hidden, the city is closed to new registrations).
    /// </summary>
    public async Task<Result> SetStatusAsync(Guid id, string? status, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        if (status is null || !Statuses.Contains(status))
        {
            return AdminErrors.InvalidRegionStatus;
        }

        var existing = await repository.GetRegionAsync(id, ct).ConfigureAwait(false);
        if (existing is not { Kind: "city" })
        {
            return AdminErrors.RegionNotFound;
        }

        if (existing.OperatingStatus == status)
        {
            return Result.Success();
        }

        if (status != "hidden" && (existing.Latitude is null || existing.Longitude is null))
        {
            return AdminErrors.InvalidCity; // a city needs a centre point before it can be offered
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.SetCityStatusAsync(id, status, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "region.status_changed", "region", id, new
        {
            existing.NameEn,
            Old = existing.OperatingStatus,
            New = status,
            existing.ApprovedProviders,
            existing.OtherProviders,
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Which services the city offers: "all", or "selected" with the chosen trades (covering all their services, also
    /// ones added later) and single services. A service whose trade is also chosen is dropped as redundant. Narrowing a
    /// city never touches professionals' services or bookings; the services only stop being offered to new customers.
    /// </summary>
    public async Task<Result> SetServicesAsync(Guid id, string? scope, IReadOnlyList<Guid>? categoryIds, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        if (scope is not ("all" or "selected"))
        {
            return AdminErrors.InvalidRegionServices;
        }

        var existing = await repository.GetRegionAsync(id, ct).ConfigureAwait(false);
        if (existing is not { Kind: "city" })
        {
            return AdminErrors.RegionNotFound;
        }

        Guid[] selected = [];
        if (scope == "selected")
        {
            var requested = (categoryIds ?? []).Distinct().ToArray();
            if (requested.Length is 0 or > MaxSelectedCategories)
            {
                return AdminErrors.InvalidRegionServices;
            }

            var found = await repository.FindActiveCategoriesAsync(requested, ct).ConfigureAwait(false);
            if (found.Count != requested.Length)
            {
                return AdminErrors.InvalidRegionServices;
            }

            var trades = found.Where(c => c.ParentId is null).Select(c => c.Id).ToHashSet();
            selected = found.Where(c => c.ParentId is null || !trades.Contains(c.ParentId.Value)).Select(c => c.Id).Order().ToArray();
        }

        var before = await repository.GetRegionCategoryIdsAsync(id, ct).ConfigureAwait(false);
        if (existing.ServiceScope == scope && before.Order().SequenceEqual(selected))
        {
            return Result.Success();
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.SetRegionServicesAsync(id, scope, selected, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "region.services_changed", "region", id, new
        {
            existing.NameEn,
            Old = new { Scope = existing.ServiceScope, CategoryIds = before },
            New = new { Scope = scope, CategoryIds = selected },
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private const int MaxSelectedCategories = 500;

    private static bool IsValid(AdminRegion city) =>
        city.Slug.Length is >= 1 and <= 60
        && city.NameEn.Length is >= 1 and <= 120
        && city.NameHi.Length is >= 1 and <= 120
        && city.Latitude is >= 6 and <= 38
        && city.Longitude is >= 68 and <= 98
        && city.ServiceRadiusKm is >= 1 and <= 200;

    /// <summary>"Navi Mumbai" → "navi-mumbai".</summary>
    private static string SlugOf(string? name) =>
        NonSlug().Replace((name ?? string.Empty).Trim().ToLowerInvariant(), "-").Trim('-');

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlug();
}
