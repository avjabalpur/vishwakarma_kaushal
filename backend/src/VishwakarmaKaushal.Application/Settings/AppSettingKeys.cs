namespace VishwakarmaKaushal.Application.Settings;

/// <summary>
/// Keys of the platform settings admins can change (app_settings). Each must also exist as a row, added by a
/// migration with its type, limits and default. Code reads values through <see cref="IAppSettings"/>.
/// </summary>
public static class AppSettingKeys
{
    public const string ProviderJoiningFeeEnabled = "provider.joining_fee.enabled";
    public const string ProviderJoiningFeeAmountPaise = "provider.joining_fee.amount_paise";
    public const string ProviderJoiningFeeRequiredBeforeApproval = "provider.joining_fee.required_before_approval";
    public const string ProviderWelcomeKitEnabled = "provider.welcome_kit.enabled";

    /// <summary>The business fee shown for a team size band (paise); see Domain.Providers.TeamSizeBands.</summary>
    public static string BusinessFeePaise(string teamSizeBand) => $"provider.business_fee.band_{teamSizeBand}_paise";

    public const string CustomerMaxOpenRequests = "customer.max_open_requests";
    public const string BookingReviewWindowDays = "booking.review_window_days";
    public const string BookingResponseHours = "booking.response_hours";
    public const string SupportPhone = "support.phone";
    public const string SupportEmail = "support.email";
    public const string FeedbackDailyLimit = "feedback.daily_limit";

    // Platform commission (docs/architecture/commission.md).
    public const string CommissionRateIndividualBps = "commission.rate_individual_bps";
    public const string CommissionRateBusinessBps = "commission.rate_business_bps";
    public const string CommissionMinPaise = "commission.min_paise";
    public const string CommissionMaxPaise = "commission.max_paise";
    public const string CommissionDueDays = "commission.due_days";
    public const string CommissionWarningDays = "commission.warning_days";
    public const string CommissionPaymentInstructions = "commission.payment_instructions";
}
