using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.HostedServices;

public sealed class AutoConfirmCompletionJob(
    IServiceScopeFactory scopeFactory,
    ILogger<AutoConfirmCompletionJob> logger) : BackgroundService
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
                    .GetRequiredService<IBookingService>();

                var completed = await service.AutoConfirmDueAsync(stoppingToken);

                if (completed > 0)
                {
                    logger.LogInformation(
                        "Auto-confirmed {Count} bookings.",
                        completed);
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
                    "Failed to auto-confirm due bookings.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
