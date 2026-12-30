using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Api.Authorization;
using NursingMarketplace.Api.Services;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Auth;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

internal sealed class TestHost : IAsyncDisposable
{
    public const string PaymentWebhookSecret = "test-payment-webhook-secret";

    private readonly SqliteConnection _connection;
    private readonly string _fileRootPath;

    private TestHost(
        SqliteConnection connection,
        ServiceProvider services,
        FakeClock clock,
        CapturingSmsSender sms,
        FakeCurrentUser currentUser,
        FakeChatPublisher chatPublisher,
        FakeNotificationPublisher notificationPublisher,
        FakeUserPresenceTracker presence,
        string fileRootPath)
    {
        _connection = connection;
        Services = services;
        Clock = clock;
        Sms = sms;
        CurrentUser = currentUser;
        ChatPublisher = chatPublisher;
        NotificationPublisher = notificationPublisher;
        Presence = presence;
        _fileRootPath = fileRootPath;
    }

    public ServiceProvider Services { get; }

    public FakeClock Clock { get; }

    public CapturingSmsSender Sms { get; }

    public FakeCurrentUser CurrentUser { get; }

    public FakeChatPublisher ChatPublisher { get; }

    public FakeNotificationPublisher NotificationPublisher { get; }

    public FakeUserPresenceTracker Presence { get; }

    public static async Task<TestHost> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var clock = new FakeClock();
        var sms = new CapturingSmsSender();
        var currentUser = new FakeCurrentUser();
        var chatPublisher = new FakeChatPublisher();
        var notificationPublisher = new FakeNotificationPublisher();
        var presence = new FakeUserPresenceTracker();
        var jwtKey = new string('k', 64);
        var fileRootPath = Path.Combine(
            Path.GetTempPath(),
            "NursingMarketplaceTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(fileRootPath);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = jwtKey,
                ["Jwt:Issuer"] = "NursingMarketplace.Tests",
                ["Jwt:Audience"] = "NursingMarketplace.Tests",
                ["Otp:HashKey"] = new string('h', 64)
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddMemoryCache();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IClock>(clock);
        services.AddSingleton<ISmsSender>(sms);
        services.AddSingleton<IChatPublisher>(chatPublisher);
        services.AddSingleton<INotificationPublisher>(notificationPublisher);
        services.AddSingleton<IUserPresenceTracker>(presence);
        services.AddSingleton<FakeCurrentUser>(currentUser);
        services.AddSingleton<ICurrentUser>(
            provider => provider.GetRequiredService<FakeCurrentUser>());
        services.AddDbContext<ApplicationDbContext>(
            options => options.UseSqlite(connection));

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
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<JwtOptions>(options =>
        {
            options.Key = jwtKey;
            options.Issuer = "NursingMarketplace.Tests";
            options.Audience = "NursingMarketplace.Tests";
            options.AccessTokenMinutes = 15;
            options.RefreshTokenDays = 30;
        });

        services.Configure<OtpOptions>(options =>
        {
            options.ExpiryMinutes = 5;
            options.MaxAttempts = 5;
            options.ResendCooldownSeconds = 60;
            options.HashKey = new string('h', 64);
        });

        services.Configure<FileStorageOptions>(options =>
        {
            options.RootPath = fileRootPath;
            options.MaxFileSizeBytes = 10 * 1024 * 1024;
        });

        services.Configure<PaymentOptions>(options =>
        {
            options.Provider = "Fake";
            options.Currency = "EGP";
            options.FakeWebhookSecret = PaymentWebhookSecret;
        });

        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IReferenceService, ReferenceService>();
        services.AddScoped<IAdminReferenceService, AdminReferenceService>();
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
        services.AddScoped<IPaymentProviderRegistry, PaymentProviderRegistry>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IRefundService, RefundService>();
        services.AddScoped<ISettlementService, SettlementService>();
        services.AddScoped<IAdminSettingsService, AdminSettingsService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<INewRequestNotifierService, NewRequestNotifierService>();
        services.AddSingleton<IFieldEncryptor, DataProtectionFieldEncryptor>();

        services.AddApiAuthorization();

        var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var roleManager =
            scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        foreach (var role in new[]
                 {
                     AppRoles.Client,
                     AppRoles.Nurse,
                     AppRoles.Admin
                 })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        await ReferenceDataSeeder.SeedAsync(db);
        await PlatformSettingsSeeder.SeedAsync(db, clock);
        await SubscriptionPlanSeeder.SeedAsync(db, clock);

        return new TestHost(
            connection,
            provider,
            clock,
            sms,
            currentUser,
            chatPublisher,
            notificationPublisher,
            presence,
            fileRootPath);
    }

    public IServiceScope CreateScope() => Services.CreateScope();

    public async Task<Guid> RegisterClientAsync(
        string phone = "01000000099",
        string fullName = "Test Actor")
    {
        using var scope = CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var registration = await auth.RegisterAsync(new RegisterRequest
        {
            Role = AppRoles.Client,
            FullName = fullName,
            Phone = phone,
            Password = "password123"
        });

        return registration.UserId;
    }

    public async Task<Guid> RegisterNurseAsync(
        string phone = "01000000077",
        string fullName = "Test Nurse",
        string? email = null)
    {
        using var scope = CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var registration = await auth.RegisterAsync(new RegisterRequest
        {
            Role = AppRoles.Nurse,
            FullName = fullName,
            Phone = phone,
            Email = email,
            Password = "password123"
        });

        return registration.UserId;
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();

        if (Directory.Exists(_fileRootPath))
        {
            try
            {
                Directory.Delete(_fileRootPath, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }

    public string? Role { get; set; }

    public bool IsAuthenticated => UserId is not null;
}

internal sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; private set; } = DateTime.UtcNow;

    public void Advance(TimeSpan amount) => UtcNow = UtcNow.Add(amount);

    public void Set(DateTime value) => UtcNow = value;
}

internal sealed class CapturingSmsSender : ISmsSender
{
    public List<string> Messages { get; } = [];

    public Task SendAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        Messages.Add(message);
        return Task.CompletedTask;
    }

    public string LastCode()
    {
        var match = Regex.Match(
            Messages[^1],
            @"\b(\d{6})\b",
            RegexOptions.CultureInvariant);

        Assert.True(match.Success, "The SMS did not contain a 6-digit code.");
        return match.Groups[1].Value;
    }
}
