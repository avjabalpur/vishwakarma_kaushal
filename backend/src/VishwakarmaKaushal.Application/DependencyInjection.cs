using Microsoft.Extensions.DependencyInjection;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Auth.Logout;
using VishwakarmaKaushal.Application.Auth.RefreshSession;
using VishwakarmaKaushal.Application.Auth.RequestOtp;
using VishwakarmaKaushal.Application.Auth.VerifyOtp;
using VishwakarmaKaushal.Application.Users.GetMe;

namespace VishwakarmaKaushal.Application;

public static class DependencyInjection
{
    /// <summary>Registers use-case handlers (one scoped class per use case).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<RequestOtpHandler>();
        services.AddScoped<VerifyOtpHandler>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<LogoutHandler>();
        services.AddScoped<LogoutEverywhereHandler>();
        services.AddScoped<GetMeHandler>();
        services.AddScoped<VishwakarmaKaushal.Application.Users.UpdateMe.UpdateMeHandler>();

        services.AddScoped<AdminQueries>();
        services.AddScoped<AdminUserCommands>();
        services.AddScoped<AdminRoleCommands>();
        services.AddScoped<AdminCategoryCommands>();
        services.AddScoped<AdminRegionCommands>();
        services.AddScoped<AdminProviderCommands>();
        services.AddScoped<AdminEvidenceTypeCommands>();
        services.AddScoped<VishwakarmaKaushal.Application.Catalog.CatalogQueries>();
        services.AddScoped<VishwakarmaKaushal.Application.Providers.ProviderOnboarding>();
        services.AddScoped<VishwakarmaKaushal.Application.Verification.VerificationReview>();
        services.AddScoped<VishwakarmaKaushal.Application.Providers.ProviderPanel>();
        services.AddScoped<VishwakarmaKaushal.Application.Providers.ProviderPhoto>();
        services.AddScoped<VishwakarmaKaushal.Application.Notifications.NotificationFeed>();
        services.AddScoped<VishwakarmaKaushal.Application.Settings.AppSettingQueries>();
        services.AddScoped<VishwakarmaKaushal.Application.Settings.AppSettingCommands>();
        services.AddScoped<Announcements.AnnouncementQueries>();
        services.AddScoped<Announcements.AnnouncementCommands>();
        services.AddScoped<Promotions.PromoLinkQueries>();
        services.AddScoped<Promotions.PromoLinkCommands>();
        services.AddScoped<Referrals.ReferralLifecycle>();
        services.AddScoped<Commission.CommissionCharging>();
        services.AddScoped<Commission.CommissionStanding>();
        services.AddScoped<Commission.ProviderCommission>();
        services.AddScoped<Commission.CommissionManagement>();
        services.AddScoped<Referrals.ReferralQueries>();
        services.AddScoped<Referrals.ReferralCommands>();
        services.AddScoped<Offers.OfferCommands>();
        services.AddScoped<Customers.CustomerOnboarding>();
        services.AddScoped<Addresses.AddressBook>();
        services.AddScoped<VishwakarmaKaushal.Application.Providers.ProviderSearch>();
        services.AddScoped<Bookings.CustomerBookings>();
        services.AddScoped<Bookings.ProviderBookings>();
        services.AddScoped<Bookings.BookingViews>();
        services.AddScoped<VishwakarmaKaushal.Application.Providers.ProviderPortfolio>();
        services.AddScoped<Bookings.BookingSchedule>();
        services.AddScoped<Bookings.BookingExpiry>();
        services.AddScoped<Reviews.BookingReviewing>();
        services.AddScoped<Reviews.ReviewQueries>();
        services.AddScoped<Reviews.ReviewModeration>();
        services.AddScoped<Feedback.FeedbackSubmission>();
        services.AddScoped<Feedback.FeedbackManagement>();
        services.AddScoped<Bookings.AdminBookings>();
        services.AddScoped<Complaints.BookingComplaints>();
        return services;
    }
}
