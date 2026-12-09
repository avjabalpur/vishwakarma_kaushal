using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Customers;

/// <summary>
/// What a new customer gives once after their first sign-in. HomeRegionId: a live city, or null when their city is
/// not served yet. AcceptTerms must be true; it records the terms and privacy consents.
/// </summary>
public sealed record CustomerOnboardingInput(string? DisplayName, string? PreferredLocale, Guid? HomeRegionId, bool AcceptTerms);

/// <summary>A welcome offer the signed-in customer can use now (shown after onboarding; applied by the booking flow).</summary>
public sealed record WelcomeOffer(
    Guid Id,
    string NameEn,
    string? NameHi,
    string DiscountKind,
    int? PercentOff,
    long? FlatOffPaise,
    long? MaxDiscountPaise,
    long MinBookingPaise,
    int FirstBookings,
    string? CategoryNameEn,
    string? CategoryNameHi,
    DateTimeOffset? ValidUntil);

public static class CustomerPolicies
{
    /// <summary>
    /// Version of the terms of use and privacy policy a customer accepts. Placeholder until the legal pages are
    /// written; change it when they are published so later acceptances record the new version.
    /// </summary>
    public const string TermsVersion = "2026-12-09-draft";

    public static readonly string[] SupportedLocales = ["en", "hi"];
}

public static class CustomerErrors
{
    public static readonly Error InvalidOnboarding =
        Error.Validation("customer.invalid_onboarding", "Enter your name (2-100 characters) and choose English or Hindi.");

    public static readonly Error TermsRequired =
        Error.Validation("customer.terms_required", "Please accept the terms of use and privacy policy to continue.");

    public static readonly Error CityUnavailable =
        Error.Validation("customer.city_unavailable", "We are not in this city yet. Choose a city from the list.");
}

public interface ICustomerRepository
{
    /// <summary>True when the city is open to customers (operating_status 'live').</summary>
    Task<bool> IsLiveCityAsync(Guid regionId, CancellationToken ct);

    /// <summary>Saves name, language and city, marks onboarding done, and records the terms and privacy consents.</summary>
    Task CompleteOnboardingAsync(Guid userId, string displayName, string locale, Guid? homeRegionId, string termsVersion,
        DateTimeOffset now, CancellationToken ct);

    Task SetHomeCityAsync(Guid userId, Guid regionId, CancellationToken ct);

    Task<IReadOnlyList<WelcomeOffer>> GetWelcomeOffersAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
}
