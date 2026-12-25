using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Domain.Providers;

/// <summary>How a provider prices a service. Amounts are in paise (₹1 = 100).</summary>
public static class PricingTypes
{
    /// <summary>Old bookings only: the visit charge is now the professional's (see <see cref="VisitFee"/>).</summary>
    public const string PerVisit = "per_visit";
    public const string PerHour = "per_hour";
    public const string PerDay = "per_day";
    public const string Fixed = "fixed";
    public const string PerUnit = "per_unit";
    public const string StartingFrom = "starting_from";
    public const string OnInspection = "on_inspection";

    /// <summary>The pricing a service can use now.</summary>
    public static readonly IReadOnlySet<string> All = new HashSet<string> { PerHour, PerDay, Fixed, PerUnit, StartingFrom, OnInspection };

    /// <summary>Same rules as the database CHECK constraints, so the user gets a clear message first.</summary>
    public static Result Validate(string? pricingType, long? minPaise, long? maxPaise, string? unit)
    {
        if (pricingType is null || !All.Contains(pricingType))
        {
            return ProviderErrors.InvalidPricing;
        }

        if (pricingType != OnInspection && (minPaise is null or < 0))
        {
            return ProviderErrors.InvalidPricing;
        }

        if (maxPaise is not null && (minPaise is null || maxPaise < minPaise))
        {
            return ProviderErrors.InvalidPricing;
        }

        if (pricingType == PerUnit && string.IsNullOrWhiteSpace(unit))
        {
            return ProviderErrors.InvalidPricing;
        }

        return Result.Success();
    }
}

public static class ProviderErrors
{
    public static readonly Error NotStarted =
        Error.NotFound("provider.not_started", "Start your professional registration first.");

    public static readonly Error AlreadyStarted = Error.Conflict("provider.already_started", "You have already started registration.");

    public static readonly Error CityUnavailable = Error.Validation(
        "provider.city_unavailable", "Registration is not open in this city yet. Choose a city from the list.");

    public static readonly Error InvalidProfile = Error.Validation(
        "provider.invalid_profile",
        "Check your name (2-100 characters), experience (0-80 years), travel distance (1-100 km) and city.");

    public static readonly Error InvalidBusiness = Error.Validation(
        "provider.business_invalid",
        "For a business account, enter the business name (2-120 characters), choose your team size and accept that you are responsible for the workers you send.");

    public static readonly Error AccountTypeLocked = Error.Conflict(
        "provider.account_type_locked",
        "Your account is already approved, so you cannot switch between individual and business here. Contact support to change it.");

    public static readonly Error InvalidAccountTypeRequest = Error.Validation(
        "provider.account_type_request_invalid",
        "Choose the other account type. For a business, enter the business name (2-120 characters), choose your team size and accept that you are responsible for the workers you send; keep the note under 500 characters.");

    public static readonly Error AccountTypeRequestNotNeeded = Error.Conflict(
        "provider.account_type_request_not_needed",
        "Your account is not approved yet, so you can change the account type yourself in your profile.");

    public static readonly Error AccountTypeRequestPending = Error.Conflict(
        "provider.account_type_request_pending", "You already have a request waiting for our team. Withdraw it to send a different one.");

    public static readonly Error NoAccountTypeRequest = Error.NotFound(
        "provider.no_account_type_request", "There is no request waiting to withdraw.");

    public static readonly Error VisitFeeLocked = Error.Conflict(
        "provider.visit_fee_locked",
        "Your account is approved, so a change to your visit charge needs our team's approval. Send a request with the reason.");

    public static readonly Error InvalidVisitFeeRequest = Error.Validation(
        "provider.visit_fee_request_invalid",
        "Enter a visit charge different from your current one (₹1 to ₹1,00,000, or empty for free visits; the work amount needs a visit charge) and a reason of 5 to 500 characters.");

    public static readonly Error VisitFeeRequestNotNeeded = Error.Conflict(
        "provider.visit_fee_request_not_needed", "Your account is not approved yet, so you can change the visit charge yourself.");

    public static readonly Error VisitFeeRequestPending = Error.Conflict(
        "provider.visit_fee_request_pending", "You already have a visit charge request waiting for our team. Withdraw it to send a different one.");

    public static readonly Error NoVisitFeeRequest = Error.NotFound(
        "provider.no_visit_fee_request", "There is no visit charge request waiting to withdraw.");

    public static readonly Error InvalidPricing = Error.Validation(
        "provider.invalid_pricing",
        "Check the prices: enter a starting price (unless priced after inspection), a maximum not below it, and a unit for per-unit pricing.");

    public static readonly Error InvalidVisitFee = Error.Validation(
        "provider.invalid_visit_fee",
        "Enter a visit charge from ₹1 to ₹1,00,000, or leave it empty for free visits. The work amount above which the visit is free needs a visit charge and must be above ₹0.");

    public static readonly Error InvalidServices =
        Error.Validation("provider.invalid_services", "Choose at least one service (up to 30), each only once, from the service list.");

    public static readonly Error ServiceUnavailableInCity = Error.Validation(
        "provider.service_unavailable_in_city", "One or more of these services are not offered in your city yet. Choose from the list.");

    public static readonly Error InvalidCommunity = Error.Validation(
        "provider.invalid_community",
        "Fill in your community (sub-community) and check the lengths; the reference phone must be a valid mobile number.");

    public static readonly Error InvalidDocument =
        Error.Validation("provider.invalid_document", "Upload a JPG, PNG, WebP or PDF file up to 5 MB for a listed document type.");

    public static readonly Error ConsentRequired =
        Error.Validation("provider.consent_required", "Please agree that your documents are used only for verification.");

    public static readonly Error Incomplete = Error.Validation(
        "provider.incomplete",
        "Complete your profile, services, community details and the required documents before submitting.");

    public static readonly Error NotApproved = Error.Forbidden("provider.not_approved", "Your professional profile is not approved yet.");

    public static readonly Error Suspended = Error.Forbidden("provider.suspended", "Your professional profile is suspended.");
}
