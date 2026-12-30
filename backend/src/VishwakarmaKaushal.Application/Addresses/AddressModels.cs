using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Addresses;

/// <summary>A saved address. The city is one of our live cities; its name comes from the region.</summary>
public sealed record AddressDto(
    Guid Id,
    string? Label,
    string Line1,
    string? Line2,
    string? Landmark,
    string? Locality,
    string Pincode,
    Guid? RegionId,
    string City,
    string? CityNameHi,
    string State,
    double? Latitude,
    double? Longitude,
    bool IsDefault);

/// <summary>Label: free text such as Home or Work. Latitude/Longitude: optional point from the browser's GPS.</summary>
public sealed record AddressInput(
    string? Label,
    string? Line1,
    string? Line2,
    string? Landmark,
    string? Locality,
    string? Pincode,
    Guid? RegionId,
    double? Latitude,
    double? Longitude,
    bool IsDefault);

/// <summary>A live city's English name and its state's English name, stored as text on the address.</summary>
public sealed record AddressCity(string City, string State);

public static class AddressErrors
{
    public static readonly Error NotFound = Error.NotFound("address.not_found", "Address not found.");

    public static readonly Error Invalid = Error.Validation(
        "address.invalid",
        "Enter the house or flat (up to 200 characters), a 6-digit pincode and a city from the list; keep the other fields short.");

    public static readonly Error TooMany = Error.Validation("address.too_many", "You can save up to 10 addresses. Remove one first.");
}

public interface IAddressRepository
{
    Task<IReadOnlyList<AddressDto>> ListAsync(Guid userId, CancellationToken ct);

    /// <summary>Locks the user until the transaction ends, so changes to their addresses happen one at a time.</summary>
    Task LockOwnerAsync(Guid userId, CancellationToken ct);

    Task<int> CountAsync(Guid userId, CancellationToken ct);

    /// <summary>The live city's names, or null when the region is not a live city.</summary>
    Task<AddressCity?> GetLiveCityAsync(Guid regionId, CancellationToken ct);

    Task CreateAsync(Guid id, Guid userId, AddressInput input, AddressCity city, DateTimeOffset now, CancellationToken ct);

    /// <summary>False when the address is not the user's (or deleted).</summary>
    Task<bool> UpdateAsync(Guid id, Guid userId, AddressInput input, AddressCity city, CancellationToken ct);

    /// <summary>Soft delete; false when the address is not the user's.</summary>
    Task<bool> DeleteAsync(Guid id, Guid userId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Makes this address the default and clears the flag on the user's others.</summary>
    Task SetDefaultAsync(Guid id, Guid userId, CancellationToken ct);

    /// <summary>When the user has addresses but none is default, the newest becomes default.</summary>
    Task EnsureDefaultAsync(Guid userId, CancellationToken ct);
}
