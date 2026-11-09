using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Data;

namespace NursingMarketplace.Api.Data;

public static class DatabaseInitializationExtensions
{
    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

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
}
