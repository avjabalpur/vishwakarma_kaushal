namespace VishwakarmaKaushal.Application.Auth;

/// <summary>
/// Permission codes the API checks. Each must also exist as a row in the permissions table (added by a migration).
/// Roles are data; the API never checks role names.
/// </summary>
public static class Permissions
{
    // customer
    public const string RequestCreate = "marketplace.request.create";
    public const string BookingCreate = "marketplace.booking.create";
    public const string ReviewCreate = "marketplace.review.create";
    public const string ComplaintCreate = "marketplace.complaint.create";

    // customer and provider
    public const string FeedbackCreate = "feedback.create";

    // provider
    public const string ProviderProfileManage = "provider.profile.manage";
    public const string VerificationApply = "verification.apply";
    public const string QuotationCreate = "marketplace.quotation.create";
    public const string BookingFulfil = "marketplace.booking.fulfil";

    // administration
    public const string VerificationReview = "verification.review";
    public const string VerificationDocumentsView = "verification.documents.view";
    public const string ProviderSuspend = "provider.suspend";
    public const string CatalogManage = "catalog.manage";
    public const string ReviewModerate = "marketplace.review.moderate";
    public const string ComplaintManage = "marketplace.complaint.manage";
    public const string UsersView = "users.view";
    public const string UsersRolesManage = "users.roles.manage";
    public const string UsersStatusManage = "users.status.manage";
    public const string AuditView = "audit.view";
    public const string SettingsView = "settings.view";
    public const string SettingsManage = "settings.manage";
    public const string ProvidersManage = "providers.manage";
    public const string VerificationTypesManage = "verification.types.manage";
    public const string AnnouncementsManage = "announcements.manage";
    public const string PromotionsManage = "promotions.manage";
    public const string ReferralsManage = "referrals.manage";
    public const string FeedbackManage = "feedback.manage";
    public const string BookingManage = "marketplace.booking.manage";
    public const string CommissionView = "commission.view";
    public const string CommissionManage = "commission.manage";

    public static IReadOnlyList<string> All { get; } =
    [
        RequestCreate, BookingCreate, ReviewCreate, ComplaintCreate,
        ProviderProfileManage, VerificationApply, QuotationCreate, BookingFulfil,
        VerificationReview, VerificationDocumentsView, ProviderSuspend, CatalogManage,
        ReviewModerate, ComplaintManage, UsersView, UsersRolesManage, UsersStatusManage, AuditView,
        SettingsView, SettingsManage, ProvidersManage, VerificationTypesManage, AnnouncementsManage,
        PromotionsManage, ReferralsManage, FeedbackCreate, FeedbackManage, BookingManage, CommissionView, CommissionManage,
    ];

    /// <summary>Held only by the Super Admin role; the API refuses to add them to any other role.</summary>
    public static IReadOnlyList<string> Reserved { get; } = [UsersRolesManage, SettingsManage];

    /// <summary>What customers and professionals hold for their own work. Anyone holding more is an admin of some kind.</summary>
    private static readonly HashSet<string> Personal = new(StringComparer.Ordinal)
    {
        RequestCreate, BookingCreate, ReviewCreate, ComplaintCreate, FeedbackCreate,
        ProviderProfileManage, VerificationApply, QuotationCreate, BookingFulfil,
    };

    public static bool IsAdministrative(IEnumerable<string> permissions) => permissions.Any(p => !Personal.Contains(p));
}
