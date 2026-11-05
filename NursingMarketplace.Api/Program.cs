
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// ASP.NET Core Identity
builder.Services
    .AddIdentityCore<ApplicationUser>()
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddControllers();

// JWT Authentication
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

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    builder.Configuration["Jwt:Key"]!
                )
            ),

            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Nursing Marketplace API",
        Version = "v1",
        Description = "Nursing Marketplace REST API"
    });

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

// Initial Admin Seeding
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var configuration = services.GetRequiredService<IConfiguration>();

    const string adminRole = "Admin";

    var adminEmail = configuration["InitialAdmin:Email"]
        ?? throw new Exception("InitialAdmin:Email is missing.");

    var adminPassword = configuration["InitialAdmin:Password"]
        ?? throw new Exception("InitialAdmin:Password is missing.");

    var adminFullName = configuration["InitialAdmin:FullName"]
        ?? throw new Exception("InitialAdmin:FullName is missing.");

    var adminPhone = configuration["InitialAdmin:PhoneNumber"]
        ?? throw new Exception("InitialAdmin:PhoneNumber is missing.");

    // Create Admin role if it doesn't exist.
    if (!await roleManager.RoleExistsAsync(adminRole))
    {
        var roleResult = await roleManager.CreateAsync(
            new IdentityRole<Guid>(adminRole)
        );

        if (!roleResult.Succeeded)
        {
            throw new Exception(string.Join(", ",
                roleResult.Errors.Select(e => e.Description)));
        }
    }

    // Find or create the initial admin.
    var admin = await userManager.FindByEmailAsync(adminEmail);

    if (admin is null)
    {
        admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = adminFullName,
            PhoneNumber = adminPhone,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            admin,
            adminPassword
        );

        if (!createResult.Succeeded)
        {
            throw new Exception(string.Join(", ",
                createResult.Errors.Select(e => e.Description)));
        }
    }

    // Assign Admin role if not already assigned.
    if (!await userManager.IsInRoleAsync(admin, adminRole))
    {
        var roleResult = await userManager.AddToRoleAsync(admin, adminRole);

        if (!roleResult.Succeeded)
        {
            throw new Exception(string.Join(", ",
                roleResult.Errors.Select(e => e.Description)));
        }
    }
}

// HTTP Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Nursing Marketplace API v1"
        );
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
