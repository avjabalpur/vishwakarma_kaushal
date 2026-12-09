using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Customers;

/// <summary>
/// A new customer's first steps: name, language, city and terms (one save), then the welcome offers they can use.
/// Everything is "me"-scoped.
/// </summary>
public sealed class CustomerOnboarding(ICustomerRepository repository, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    public async Task<Result> CompleteAsync(CustomerOnboardingInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var userId = currentUser.RequireUserId();

        var name = input.DisplayName?.Trim() ?? string.Empty;
        var locale = input.PreferredLocale?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 100 || !CustomerPolicies.SupportedLocales.Contains(locale))
        {
            return CustomerErrors.InvalidOnboarding;
        }

        if (!input.AcceptTerms) return CustomerErrors.TermsRequired;

        if (input.HomeRegionId is { } regionId && !await repository.IsLiveCityAsync(regionId, ct).ConfigureAwait(false))
        {
            return CustomerErrors.CityUnavailable;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CompleteOnboardingAsync(userId, name, locale, input.HomeRegionId, CustomerPolicies.TermsVersion, clock.UtcNow, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>The city the signed-in user browses services in (a live city); chosen on the services page.</summary>
    public async Task<Result> SetHomeCityAsync(Guid regionId, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        if (!await repository.IsLiveCityAsync(regionId, ct).ConfigureAwait(false)) return CustomerErrors.CityUnavailable;
        await repository.SetHomeCityAsync(userId, regionId, ct).ConfigureAwait(false);
        return Result.Success();
    }

    public Task<IReadOnlyList<WelcomeOffer>> GetWelcomeOffersAsync(CancellationToken ct) =>
        repository.GetWelcomeOffersAsync(currentUser.RequireUserId(), clock.UtcNow, ct);
}
