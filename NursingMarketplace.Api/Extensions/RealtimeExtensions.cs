using System.Text.Json.Serialization;
using NursingMarketplace.Api.Services;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Extensions;

public static class RealtimeExtensions
{
    public const string ChatHubPath = "/hubs/chat";

    public const string NotificationHubPath = "/hubs/notifications";

    public static IServiceCollection AddRealtime(
        this IServiceCollection services)
    {
        services
            .AddSignalR()
            .AddJsonProtocol(options =>
            {
                options.PayloadSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });

        services.AddSingleton<IUserPresenceTracker, UserPresenceTracker>();
        services.AddSingleton<IChatPublisher, SignalRChatPublisher>();
        services.AddSingleton<INotificationPublisher, SignalRNotificationPublisher>();

        return services;
    }
}
