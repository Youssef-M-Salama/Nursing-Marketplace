using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.HostedServices;

public sealed class ExpireRequestsJob(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpireRequestsJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider
                    .GetRequiredService<ICareRequestService>();

                var expired = await service.ExpireDueAsync(stoppingToken);

                if (expired > 0)
                {
                    logger.LogInformation(
                        "Expired {Count} care requests.",
                        expired);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Failed to expire due care requests.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
