using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
    private readonly SqliteConnection _connection;

    private TestHost(
        SqliteConnection connection,
        ServiceProvider services,
        FakeClock clock,
        CapturingSmsSender sms)
    {
        _connection = connection;
        Services = services;
        Clock = clock;
        Sms = sms;
    }

    public ServiceProvider Services { get; }

    public FakeClock Clock { get; }

    public CapturingSmsSender Sms { get; }

    public static async Task<TestHost> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var clock = new FakeClock();
        var sms = new CapturingSmsSender();
        var jwtKey = new string('k', 64);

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
        services.AddSingleton<INotificationService, NoOpNotificationService>();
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

        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IReferenceService, ReferenceService>();
        services.AddScoped<IAdminReferenceService, AdminReferenceService>();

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

        return new TestHost(connection, provider, clock, sms);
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

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();
    }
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
