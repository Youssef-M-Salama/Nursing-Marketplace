using NursingMarketplace.Api.Authentication;
using NursingMarketplace.Api.Authorization;
using NursingMarketplace.Api.Configuration;
using NursingMarketplace.Api.Data;
using NursingMarketplace.Api.Extensions;
using NursingMarketplace.Api.Hubs;
using NursingMarketplace.Api.Middleware;
using NursingMarketplace.Api.RateLimiting;
using NursingMarketplace.Api.Swagger;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilogLogging();

ConfigurationValidator.Validate(builder.Configuration);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddApiAuthorization();
builder.Services.AddApiControllers();
builder.Services.AddRealtime();
builder.Services.AddAuthRateLimiting();
builder.Services.AddSwaggerDocumentation();

var app = builder.Build();

await app.InitializeDatabaseAsync();

app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodeProblemResponses();

app.UseSwaggerDocumentation();

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>(RealtimeExtensions.ChatHubPath);
app.MapHub<NotificationHub>(RealtimeExtensions.NotificationHubPath);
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

public partial class Program
{
}
