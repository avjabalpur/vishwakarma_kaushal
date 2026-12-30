using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Addresses;

/// <summary>
/// The signed-in user's saved addresses (up to 10, one default). Ownership is checked in every query: an id that is
/// not the user's is "not found".
/// </summary>
public sealed partial class AddressBook(IAddressRepository repository, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    private const int MaxAddresses = 10;

    public Task<IReadOnlyList<AddressDto>> ListAsync(CancellationToken ct) => repository.ListAsync(currentUser.RequireUserId(), ct);

    public async Task<Result<Guid>> CreateAsync(AddressInput input, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var checkedInput = await ValidateAsync(input, ct).ConfigureAwait(false);
        if (checkedInput.IsFailure) return checkedInput.Error!;
        var (clean, city) = checkedInput.Value;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockOwnerAsync(userId, ct).ConfigureAwait(false);
        if (await repository.CountAsync(userId, ct).ConfigureAwait(false) >= MaxAddresses) return AddressErrors.TooMany;

        var id = Guid.CreateVersion7(clock.UtcNow);
        await repository.CreateAsync(id, userId, clean with { IsDefault = false }, city, clock.UtcNow, ct).ConfigureAwait(false);
        if (clean.IsDefault) await repository.SetDefaultAsync(id, userId, ct).ConfigureAwait(false);
        await repository.EnsureDefaultAsync(userId, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return id;
    }

    public async Task<Result> UpdateAsync(Guid id, AddressInput input, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var checkedInput = await ValidateAsync(input, ct).ConfigureAwait(false);
        if (checkedInput.IsFailure) return checkedInput.Error!;
        var (clean, city) = checkedInput.Value;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockOwnerAsync(userId, ct).ConfigureAwait(false);
        if (!await repository.UpdateAsync(id, userId, clean, city, ct).ConfigureAwait(false)) return AddressErrors.NotFound;
        if (clean.IsDefault) await repository.SetDefaultAsync(id, userId, ct).ConfigureAwait(false);
        await repository.EnsureDefaultAsync(userId, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockOwnerAsync(userId, ct).ConfigureAwait(false);
        if (!await repository.DeleteAsync(id, userId, clock.UtcNow, ct).ConfigureAwait(false)) return AddressErrors.NotFound;
        await repository.EnsureDefaultAsync(userId, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<Result<(AddressInput Clean, AddressCity City)>> ValidateAsync(AddressInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var clean = input with
        {
            Label = Clean(input.Label),
            Line1 = input.Line1?.Trim() ?? string.Empty,
            Line2 = Clean(input.Line2),
            Landmark = Clean(input.Landmark),
            Locality = Clean(input.Locality),
            Pincode = input.Pincode?.Trim() ?? string.Empty,
        };

        var pointValid = (clean.Latitude, clean.Longitude) switch
        {
            (null, null) => true,
            ({ } lat, { } lng) => lat is >= -90 and <= 90 && lng is >= -180 and <= 180,
            _ => false,
        };

        if (clean.Line1!.Length is < 1 or > 200 || clean.Line2?.Length > 200 || clean.Landmark?.Length > 120
            || clean.Locality?.Length > 120 || clean.Label?.Length > 40 || !Pincode().IsMatch(clean.Pincode!)
            || clean.RegionId is null || !pointValid)
        {
            return AddressErrors.Invalid;
        }

        var city = await repository.GetLiveCityAsync(clean.RegionId.Value, ct).ConfigureAwait(false);
        if (city is null) return AddressErrors.Invalid;
        return (clean, city);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("^[1-9][0-9]{5}$")]
    private static partial Regex Pincode();
}
