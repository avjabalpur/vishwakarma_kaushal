using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Infrastructure.Admin;
using VishwakarmaKaushal.Infrastructure.Audit;
using VishwakarmaKaushal.Infrastructure.Auth;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;
using VishwakarmaKaushal.Infrastructure.Persistence.Health;
using VishwakarmaKaushal.Infrastructure.Persistence.Migrations;
using VishwakarmaKaushal.Infrastructure.Persistence.Seeding;

namespace VishwakarmaKaushal.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Tag used by /health/ready.</summary>
    public const string ReadinessTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        AddPersistence(services, configuration);
        AddAuth(services, configuration, environment);

        services.AddScoped<IAuditLog, AuditLog>();
        services.AddScoped<IAdminReadRepository, AdminReadRepository>();
        services.AddScoped<IAdminWriteRepository, AdminWriteRepository>();
        services.AddScoped<Application.Catalog.ICatalogRepository, Catalog.CatalogRepository>();
        services.AddScoped<Application.Providers.Abstractions.IProviderRepository, Providers.ProviderRepository>();
        services.AddScoped<Application.Providers.Abstractions.INotificationWriter, Providers.NotificationWriter>();
        services.AddScoped<Application.Verification.IVerificationReviewRepository, Providers.VerificationReviewRepository>();
        services.AddScoped<Application.Providers.Abstractions.IProviderPanelRepository, Providers.ProviderPanelRepository>();
        services.AddScoped<Application.Notifications.INotificationRepository, Notifications.NotificationRepository>();
        services.AddScoped<Application.Settings.IAppSettingRepository, Settings.AppSettingRepository>();
        services.AddScoped<Application.Settings.IAppSettings, Settings.AppSettingsCache>();
        services.AddScoped<Application.Announcements.IAnnouncementRepository, Announcements.AnnouncementRepository>();
        services.AddScoped<Application.Promotions.IPromoLinkRepository, Promotions.PromoLinkRepository>();
        services.AddScoped<Application.Referrals.IReferralRepository, Referrals.ReferralRepository>();
        services.AddScoped<Application.Commission.ICommissionRepository, Commission.CommissionRepository>();
        services.AddScoped<Application.Offers.IOfferRepository, Offers.OfferRepository>();
        services.AddScoped<Application.Customers.ICustomerRepository, Customers.CustomerRepository>();
        services.AddScoped<Application.Addresses.IAddressRepository, Customers.AddressRepository>();
        services.AddScoped<Application.Providers.IProviderSearchRepository, Providers.ProviderSearchRepository>();
        services.AddScoped<Application.Providers.IPortfolioRepository, Providers.PortfolioRepository>();
        services.AddScoped<Application.Bookings.IBookingRepository, Bookings.BookingRepository>();
        services.AddScoped<Application.Bookings.IBookingScheduleRepository, Bookings.BookingScheduleRepository>();
        services.AddHostedService<BackgroundJobs.BookingExpiryJob>();
        services.AddHostedService<BackgroundJobs.CommissionStandingJob>();
        services.AddScoped<Application.Reviews.IReviewRepository, Reviews.ReviewRepository>();
        services.AddScoped<Application.Feedback.IFeedbackRepository, Feedback.FeedbackRepository>();
        services.AddScoped<Application.Complaints.IComplaintRepository, Complaints.ComplaintRepository>();
        services.AddOptions<Storage.StorageOptions>().BindConfiguration(Storage.StorageOptions.SectionName);
        services.AddSingleton<IFileStorage, Storage.LocalFileStorage>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        return services;
    }

    /// <summary>Applies pending migrations (and development seeds). Throws, and so stops startup, on failure.</summary>
    public static Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
        => services.GetRequiredService<DatabaseMigrator>().MigrateAsync(cancellationToken);

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        var database = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Database is not configured. Set it in appsettings.Development.json locally, " +
                "or with the ConnectionStrings__Database environment variable on servers.");
        }

        var migrations = configuration.GetConnectionString("Migrations");
        services.AddSingleton(new DatabaseConnectionStrings(
            Database: database,
            Migrations: string.IsNullOrWhiteSpace(migrations) ? database : migrations));

        services.AddOptions<PaginationPolicy>()
            .Bind(configuration.GetSection(PaginationPolicy.SectionName))
            .Validate(o => o.DefaultPage >= 1, "PaginationPolicy:DefaultPage must be 1 or more.")
            .Validate(o => o.MaxPageSize is >= 1 and <= 200, "PaginationPolicy:MaxPageSize must be 1-200.")
            .Validate(o => o.DefaultPageSize >= 1 && o.DefaultPageSize <= o.MaxPageSize,
                "PaginationPolicy:DefaultPageSize must be 1 to PaginationPolicy:MaxPageSize.")
            .ValidateOnStart();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<PaginationPolicy>>().Value);

        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(o => o.MigrationLockTimeoutSeconds is > 0 and <= 3600, "Database:MigrationLockTimeoutSeconds must be 1-3600.")
            .ValidateOnStart();

        // One pooled data source; each request gets one connection through DbSession.
        services.AddSingleton(_ => NpgsqlDataSource.Create(database));
        services.AddScoped<DbSession>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DbSession>());

        services.AddSingleton<MigrationCatalog>();
        services.AddSingleton<MigrationStatusProvider>();
        services.AddSingleton<DevelopmentDataSeeder>();
        services.AddSingleton<DatabaseMigrator>();

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: [ReadinessTag])
            .AddCheck<MigrationHealthCheck>("migrations", tags: [ReadinessTag]);
    }

    private static void AddAuth(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var otpSection = configuration.GetSection(OtpOptions.SectionName);
        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        var otp = otpSection.Get<OtpOptions>() ?? new OtpOptions();
        var jwt = jwtSection.Get<JwtSettings>() ?? new JwtSettings();

        // Fails startup in Production with the fixed OTP, no sender, or missing keys.
        AuthStartupGuard.EnsureSafe(otp, jwt, environment);

        services.AddOptions<OtpOptions>().Bind(otpSection)
            .Validate(o => o.CodeLength is >= 4 and <= 8, "Otp:CodeLength must be 4-8.")
            .Validate(o => !o.UsesFixedCode || o.FixedCode.Length == o.CodeLength, "Otp:FixedCode must have Otp:CodeLength digits.")
            .ValidateOnStart();
        services.AddOptions<JwtSettings>().Bind(jwtSection)
            .Validate(o => o.AccessTokenMinutes is > 0 and <= 60, "Auth:Jwt:AccessTokenMinutes must be 1-60.")
            .Validate(o => o.RefreshTokenDays is > 0 and <= 90, "Auth:Jwt:RefreshTokenDays must be 1-90.")
            .ValidateOnStart();

        if (otp.UsesFixedCode)
        {
            services.AddSingleton<IOtpCodeGenerator, FixedOtpCodeGenerator>();
        }
        else
        {
            services.AddSingleton<IOtpCodeGenerator, RandomOtpCodeGenerator>();
        }

        if (!string.Equals(otp.Sender, "None", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unknown Otp:Sender '{otp.Sender}'. Only 'None' exists until an SMS/WhatsApp vendor is added.");
        }

        services.AddSingleton<IOtpSender, NoOpOtpSender>();
        services.AddSingleton<IOtpHasher, HmacOtpHasher>();
        services.AddSingleton<JwtSigningKeys>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        services.AddScoped<IOtpChallengeRepository, OtpChallengeRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();

        services.AddHybridCache();
        services.AddScoped<IUserAccessCache, UserAccessCache>();
    }
}
