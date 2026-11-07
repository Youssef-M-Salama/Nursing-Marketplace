using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class ConsoleSmsSender(
    ILogger<ConsoleSmsSender> logger,
    IOptions<SmsOptions> options) : ISmsSender
{
    public Task SendAsync(
        string phoneNumber,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (options.Value.LogMessages)
        {
            logger.LogInformation(
                "SMS to {Phone}: {Message}",
                PhoneNumber.Mask(phoneNumber),
                message);
        }

        return Task.CompletedTask;
    }
}
