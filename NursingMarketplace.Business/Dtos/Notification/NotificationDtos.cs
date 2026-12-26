using System.Text.Json;
using System.Text.Json.Serialization;

namespace NursingMarketplace.Business.Dtos.Notification;

/// <summary>
/// An in-app notification for the signed-in user.
/// </summary>
public sealed class NotificationResponse
{
    /// <summary>
    /// Notification identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Stable notification type, for example <c>OfferReceived</c>.
    /// </summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// Arabic notification title.
    /// </summary>
    public string TitleAr { get; init; } = string.Empty;

    /// <summary>
    /// English notification title.
    /// </summary>
    public string TitleEn { get; init; } = string.Empty;

    /// <summary>
    /// Arabic notification body.
    /// </summary>
    public string BodyAr { get; init; } = string.Empty;

    /// <summary>
    /// English notification body.
    /// </summary>
    public string BodyEn { get; init; } = string.Empty;

    /// <summary>
    /// Optional deep-link payload such as related identifiers.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Data { get; init; }

    /// <summary>
    /// Whether the notification has been read.
    /// </summary>
    public bool IsRead { get; init; }

    /// <summary>
    /// UTC timestamp when the notification was created.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Number of unread notifications for the signed-in user.
/// </summary>
public sealed class UnreadCountResponse
{
    /// <summary>
    /// Unread notification count.
    /// </summary>
    /// <example>3</example>
    public int Count { get; init; }
}
