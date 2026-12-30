using FluentMigrator;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Migrations;

/// <summary>
/// Runs one reviewed SQL file from backend/database/migrations (embedded at build time).
/// The SQL file is the source of truth; these classes only give FluentMigrator a version and an order.
/// Forward-only: fixes are new migrations, never Down().
/// </summary>
public abstract class SqlScriptMigration(string scriptName) : ForwardOnlyMigration
{
    public override void Up() => Execute.EmbeddedScript(scriptName);
}

// Version = yyyyMMddNN. Add new migrations at the bottom with a higher number. Never change an applied one.

[Migration(2026120501, "Extensions and shared functions")]
public sealed class M0001ExtensionsAndFunctions() : SqlScriptMigration("0001_extensions_and_functions.sql");

[Migration(2026120502, "Identity: users, roles, permissions, OTP, refresh tokens, consents")]
public sealed class M0002Identity() : SqlScriptMigration("0002_identity.sql");

[Migration(2026120503, "Catalog: categories, regions, translations")]
public sealed class M0003Catalog() : SqlScriptMigration("0003_catalog.sql");

[Migration(2026120504, "Identity: addresses")]
public sealed class M0004IdentityAddresses() : SqlScriptMigration("0004_identity_addresses.sql");

[Migration(2026120505, "Storage: files")]
public sealed class M0005Storage() : SqlScriptMigration("0005_storage.sql");

[Migration(2026120506, "Provider: profiles, services, languages, work photos")]
public sealed class M0006Provider() : SqlScriptMigration("0006_provider.sql");

[Migration(2026120507, "Verification: evidence types, applications, documents")]
public sealed class M0007Verification() : SqlScriptMigration("0007_verification.sql");

[Migration(2026120508, "Marketplace: requests, quotations, bookings, reviews, complaints")]
public sealed class M0008Marketplace() : SqlScriptMigration("0008_marketplace.sql");

[Migration(2026120509, "Notification: in-app notifications")]
public sealed class M0009Notification() : SqlScriptMigration("0009_notification.sql");

[Migration(2026120510, "Audit: audit log")]
public sealed class M0010Audit() : SqlScriptMigration("0010_audit.sql");

[Migration(2026120511, "Reference data: categories, evidence types")]
public sealed class M0011ReferenceData() : SqlScriptMigration("0011_reference_data.sql");

[Migration(2026120512, "Append-only permissions for the app role")]
public sealed class M0012AppendOnlyPermissions() : SqlScriptMigration("0012_append_only_permissions.sql");

[Migration(2026120513, "Regions: states, union territories and major cities (inactive)")]
public sealed class M0013Regions() : SqlScriptMigration("0013_regions.sql");

[Migration(2026120601, "Admin: users.status.manage permission, user name search index")]
public sealed class M0014AdminPermissions() : SqlScriptMigration("0014_admin_permissions.sql");

[Migration(2026120602, "Provider: name lives only in users.display_name")]
public sealed class M0015ProviderNameFromUsers() : SqlScriptMigration("0015_provider_name_from_users.sql");

[Migration(2026120603, "Settings: app_settings, translations, settings permissions")]
public sealed class M0016AppSettings() : SqlScriptMigration("0016_app_settings.sql");

[Migration(2026120604, "Regions: operating status (hidden / onboarding / live) and service radius")]
public sealed class M0017RegionOperatingStatus() : SqlScriptMigration("0017_region_operating_status.sql");

[Migration(2026120605, "Provider admin: joining fees, welcome kits, locked evidence types, permissions")]
public sealed class M0018ProviderAdmin() : SqlScriptMigration("0018_provider_admin.sql");

[Migration(2026120801, "Regions: services offered per city (service_scope, region_categories)")]
public sealed class M0019RegionServices() : SqlScriptMigration("0019_region_services.sql");

[Migration(2026120802, "Announcements: table and announcements.manage permission")]
public sealed class M0020Announcements() : SqlScriptMigration("0020_announcements.sql");

[Migration(2026120803, "Promotions: QR code short links, daily scan counts, promotions.manage permission")]
public sealed class M0021PromoLinks() : SqlScriptMigration("0021_promo_links.sql");

[Migration(2026120804, "Referral codes, rules and rewards; welcome offers; referrals.manage permission")]
public sealed class M0022ReferralsAndOffers() : SqlScriptMigration("0022_referrals_and_offers.sql");

[Migration(2026120805, "Providers: visit charge and the work amount above which it is waived")]
public sealed class M0023ProviderVisitFee() : SqlScriptMigration("0023_provider_visit_fee.sql");

[Migration(2026120901, "Provider services: visit charge waived above a work amount (replaces the provider-wide visit charge)")]
public sealed class M0024ServiceVisitFeeWaiver() : SqlScriptMigration("0024_service_visit_fee_waiver.sql");

[Migration(2026120902, "Users: home city and customer onboarding")]
public sealed class M0025CustomerOnboarding() : SqlScriptMigration("0025_customer_onboarding.sql");

[Migration(2026120903, "Providers: PM Vishwakarma certificate checked by an admin (search priority)")]
public sealed class M0026PmVishwakarmaAndSearch() : SqlScriptMigration("0026_pm_vishwakarma_and_search.sql");

[Migration(2026120904, "Bookings: direct booking with in-booking quotation, visit charge, photos and completion code")]
public sealed class M0027BookingFlow() : SqlScriptMigration("0027_booking_flow.sql");

[Migration(2026120905, "Bookings: multi-day jobs (finish date, work updates, extra-work quotations, part payments)")]
public sealed class M0028BookingProgress() : SqlScriptMigration("0028_booking_progress.sql");

[Migration(2026120906, "Reviews: customer and professional rate each other after a completed booking; customer rating on users")]
public sealed class M0029BookingReviews() : SqlScriptMigration("0029_booking_reviews.sql");

[Migration(2026121001, "Bookings: 2-hour slots chosen by the customer, slot capacity, blocked dates, response deadline, expiry and suggested times")]
public sealed class M0030BookingSchedule() : SqlScriptMigration("0030_booking_schedule.sql");

[Migration(2026121002, "Providers: portfolio projects with work photos, hidden by admins when unsuitable")]
public sealed class M0031ProviderPortfolio() : SqlScriptMigration("0031_provider_portfolio.sql");

[Migration(2026121301, "App feedback: feedback, suggestions and complaints about the platform, answered by admins")]
public sealed class M0032AppFeedback() : SqlScriptMigration("0032_app_feedback.sql");

[Migration(2026121302, "Bookings: welcome offer kept on the booking and its discount at completion")]
public sealed class M0033BookingOffers() : SqlScriptMigration("0033_booking_offers.sql");

[Migration(2026121303, "Referral booking credit used on bookings")]
public sealed class M0034BookingCredit() : SqlScriptMigration("0034_booking_credit.sql");

[Migration(2026121304, "Admin bookings: permission and list indexes")]
public sealed class M0035AdminBookings() : SqlScriptMigration("0035_admin_bookings.sql");

[Migration(2026121305, "Complaints about bookings: one open per booking, admin list index")]
public sealed class M0036BookingComplaints() : SqlScriptMigration("0036_booking_complaints.sql");

[Migration(2026122501, "Business accounts: account type, team size band, booking workers and start code")]
public sealed class M0037BusinessAccounts() : SqlScriptMigration("0037_business_accounts.sql");

[Migration(2026122502, "Account type requests: approved professionals ask to switch individual/business; admins decide")]
public sealed class M0038AccountTypeRequests() : SqlScriptMigration("0038_account_type_requests.sql");

[Migration(2026122503, "One visit charge per professional for every booking; per-visit services become on inspection")]
public sealed class M0039ProviderVisitCharge() : SqlScriptMigration("0039_provider_visit_charge.sql");

[Migration(2026122504, "Visit charge requests: after approval a change needs an admin's approval")]
public sealed class M0040VisitFeeRequests() : SqlScriptMigration("0040_visit_fee_requests.sql");

[Migration(2026122505, "Indexes for the admin booking list views: current, upcoming and past")]
public sealed class M0041AdminBookingViews() : SqlScriptMigration("0041_admin_booking_views.sql");

[Migration(2026122701, "Platform commission: settings, booking commissions, provider ledger, running balance and block")]
public sealed class M0042Commission() : SqlScriptMigration("0042_commission.sql");

[Migration(2026122901, "Commission due 3 days after completion, reminder 1 day before")]
public sealed class M0043CommissionDueDays() : SqlScriptMigration("0043_commission_due_days.sql");

[Migration(2026122902, "Super Admin role: the only role that manages roles and changes settings")]
public sealed class M0044SuperAdmin() : SqlScriptMigration("0044_super_admin.sql");

[Migration(2026123001, "Replaced and removed verification documents are kept")]
public sealed class M0045KeepDocuments() : SqlScriptMigration("0045_keep_documents.sql");

[Migration(2026123002, "Commission settings are described in percent")]
public sealed class M0046CommissionPercentLabels() : SqlScriptMigration("0046_commission_percent_labels.sql");
