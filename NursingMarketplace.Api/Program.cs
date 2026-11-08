using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NursingMarketplace.Api.Data;
using NursingMarketplace.Api.Middleware;
using NursingMarketplace.Api.Services;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services;
using NursingMarketplace.Business.Services.Abstractions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

ValidateConfiguration(builder.Configuration);

// Options
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<OtpOptions>(
    builder.Configuration.GetSection(OtpOptions.SectionName));
builder.Services.Configure<SmsOptions>(
    builder.Configuration.GetSection(SmsOptions.SectionName));

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Time
builder.Services.AddSingleton<IClock, SystemClock>();

// ASP.NET Core Identity
builder.Services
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

// JWT Authentication
var jwt = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();

                if (context.Response.HasStarted)
                {
                    return;
                }

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";

                await context.Response.WriteAsJsonAsync(new ProblemResponse
                {
                    Type = "https://httpstatuses.io/401",
                    Title = "Unauthorized",
                    Status = StatusCodes.Status401Unauthorized,
                    Code = "UNAUTHORIZED"
                });
            },
            OnForbidden = async context =>
            {
                if (context.Response.HasStarted)
                {
                    return;
                }

                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/problem+json";

                await context.Response.WriteAsJsonAsync(new ProblemResponse
                {
                    Type = "https://httpstatuses.io/403",
                    Title = "Forbidden",
                    Status = StatusCodes.Status403Forbidden,
                    Code = "FORBIDDEN"
                });
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        AppPolicies.RequireAdmin,
        policy => policy.RequireRole(AppRoles.Admin));
});

// Reference-data caching
builder.Services.AddMemoryCache();

// Application services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IReferenceService, ReferenceService>();
builder.Services.AddScoped<IAdminReferenceService, AdminReferenceService>();
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<ISmsSender, ConsoleSmsSender>();
builder.Services.AddScoped<INotificationService, NoOpNotificationService>();

// Health checks
builder.Services.AddScoped<DatabaseHealthCheck>();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

// Controllers and consistent validation errors
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

builder.Services.AddProblemDetails();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => error.ErrorMessage)
                    .ToArray());

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Type = "https://httpstatuses.io/400"
        };

        problem.Extensions["code"] = "VALIDATION_ERROR";
        problem.Extensions["errors"] = errors;

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" }
        };
    };
});

// Rate limiting for authentication endpoints
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.HttpContext.Response.HasStarted)
        {
            return;
        }

        context.HttpContext.Response.ContentType = "application/problem+json";

        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemResponse
        {
            Type = "https://httpstatuses.io/429",
            Title = "Too many requests.",
            Status = StatusCodes.Status429TooManyRequests,
            Code = "RATE_LIMITED"
        }, cancellationToken);
    };

    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString()
                          ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            }));
});

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Nursing Marketplace API",
        Version = "v1",
        Description = "Nursing Marketplace REST API"
    });

    var apiXml = Path.Combine(
        AppContext.BaseDirectory,
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");

    if (File.Exists(apiXml))
    {
        options.IncludeXmlComments(apiXml, includeControllerXmlComments: true);
    }

    var businessXml = Path.Combine(
        AppContext.BaseDirectory,
        "NursingMarketplace.Business.xml");

    if (File.Exists(businessXml))
    {
        options.IncludeXmlComments(businessXml);
    }

    options.CustomOperationIds(description =>
        $"{description.ActionDescriptor.RouteValues["controller"]}_"
        + description.ActionDescriptor.RouteValues["action"]);

    options.SupportNonNullableReferenceTypes();
    options.SchemaFilter<NonNullableSchemaFilter>();

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT access token."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

var app = builder.Build();

// Migrate and seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    var migrateOnStartup = app.Configuration
        .GetValue<bool?>("Database:MigrateOnStartup")
        ?? app.Environment.IsDevelopment();

    if (migrateOnStartup)
    {
        await db.Database.MigrateAsync();
    }

    await SeedAdmin.SeedAsync(scope.ServiceProvider);
    await ReferenceDataSeeder.SeedAsync(db);
}

// HTTP pipeline
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Nursing Marketplace API v1");
    });
}

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

try
{
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}

static void ValidateConfiguration(IConfiguration configuration)
{
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(
            configuration.GetConnectionString("DefaultConnection")))
    {
        errors.Add("ConnectionStrings:DefaultConnection is missing.");
    }

    var jwtKey = configuration["Jwt:Key"];

    if (string.IsNullOrWhiteSpace(jwtKey)
        || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    {
        errors.Add("Jwt:Key must be at least 32 bytes.");
    }

    if (string.IsNullOrWhiteSpace(configuration["Jwt:Issuer"]))
    {
        errors.Add("Jwt:Issuer is missing.");
    }

    if (string.IsNullOrWhiteSpace(configuration["Jwt:Audience"]))
    {
        errors.Add("Jwt:Audience is missing.");
    }

    if (configuration.GetValue("InitialAdmin:Enabled", true))
    {
        if (string.IsNullOrWhiteSpace(configuration["InitialAdmin:Email"]))
        {
            errors.Add("InitialAdmin:Email is missing.");
        }

        if (string.IsNullOrWhiteSpace(configuration["InitialAdmin:FullName"]))
        {
            errors.Add("InitialAdmin:FullName is missing.");
        }

        var password = configuration["InitialAdmin:Password"];

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            errors.Add("InitialAdmin:Password must be at least 8 characters.");
        }

        if (!PhoneNumber.TryNormalize(
                configuration["InitialAdmin:PhoneNumber"],
                out _))
        {
            errors.Add(
                "InitialAdmin:PhoneNumber must be a valid international number (+20...).");
        }
    }

    if (errors.Count > 0)
    {
        throw new InvalidOperationException(
            "Invalid application configuration: "
            + string.Join(" ", errors));
    }
}

public partial class Program
{
}
