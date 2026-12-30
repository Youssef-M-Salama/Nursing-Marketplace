using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Api.HostedServices;
using NursingMarketplace.Api.Services;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Extensions;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(
            configuration.GetSection(JwtOptions.SectionName));
        services.Configure<OtpOptions>(
            configuration.GetSection(OtpOptions.SectionName));
        services.Configure<SmsOptions>(
            configuration.GetSection(SmsOptions.SectionName));
        services.Configure<FileStorageOptions>(
            configuration.GetSection(FileStorageOptions.SectionName));
        services.Configure<PaymentOptions>(
            configuration.GetSection(PaymentOptions.SectionName));

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddSingleton<IClock, SystemClock>();

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = false;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;

                options.SignIn.RequireConfirmedPhoneNumber = true;
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddDataProtection();
        services.AddMemoryCache();
        services.AddHttpContextAccessor();

        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IReferenceService, ReferenceService>();
        services.AddScoped<IAdminReferenceService, AdminReferenceService>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ISmsSender, ConsoleSmsSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<INewRequestNotifierService, NewRequestNotifierService>();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<INurseProfileService, NurseProfileService>();
        services.AddScoped<INurseVerificationService, NurseVerificationService>();
        services.AddScoped<INurseDirectoryService, NurseDirectoryService>();
        services.AddScoped<ICurrentNurseAccessor, CurrentNurseAccessor>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<IEligibilityService, EligibilityService>();
        services.AddScoped<ICareRequestService, CareRequestService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IQuotaService, QuotaService>();
        services.AddScoped<IOfferService, OfferService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IPaymentProvider, FakePaymentProvider>();
        services.AddHttpClient<PaymobPaymentProvider>();
        services.AddScoped<IPaymentProvider>(sp =>
            sp.GetRequiredService<PaymobPaymentProvider>());
        services.AddScoped<IPaymentProviderRegistry, PaymentProviderRegistry>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IRefundService, RefundService>();
        services.AddScoped<ISettlementService, SettlementService>();
        services.AddScoped<IAdminSettingsService, AdminSettingsService>();

        services.AddHostedService<ExpireRequestsJob>();
        services.AddHostedService<ExpireSubscriptionsJob>();
        services.AddHostedService<AutoConfirmCompletionJob>();
        services.AddHostedService<NewRequestNotifierJob>();

        services.AddSingleton<IFieldEncryptor, DataProtectionFieldEncryptor>();

        services.AddScoped<DatabaseHealthCheck>();
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database");

        return services;
    }
}
