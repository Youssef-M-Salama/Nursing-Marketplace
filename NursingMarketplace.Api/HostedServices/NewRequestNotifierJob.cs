using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.HostedServices;

public sealed class NewRequestNotifierJob(
    IServiceScopeFactory scopeFactory,
    ILogger<NewRequestNotifierJob> logger) : BackgroundService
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
                    .GetRequiredService<INewRequestNotifierService>();

                var created = await service.NotifyPendingAsync(stoppingToken);

                if (created > 0)
                {
                    logger.LogInformation(
                        "Created {Count} new-request notifications.",
                        created);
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
                    "Failed to create new-request notifications.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
