using Serilog;

namespace NursingMarketplace.Api.Extensions;

public static class LoggingExtensions
{
    public static IHostBuilder UseSerilogLogging(this IHostBuilder host)
        => host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext());
}
