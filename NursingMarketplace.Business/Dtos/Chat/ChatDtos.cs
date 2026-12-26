namespace NursingMarketplace.Business.Dtos.Chat;

/// <summary>
/// Content of a chat message sent through REST or SignalR.
/// </summary>
public sealed class SendMessageRequest
{
    /// <summary>
    /// Plain-text message body (maximum 2000 characters). Required when no attachment is supplied.
    /// </summary>
    /// <example>I will arrive at 9 AM.</example>
    public string? Body { get; set; }

    /// <summary>
    /// Optional identifier of a previously uploaded file with purpose <c>ChatAttachment</c>.
    /// </summary>
    public Guid? FileId { get; set; }
}

/// <summary>
/// Read cursor for marking chat messages as read.
/// </summary>
public sealed class MarkChatReadRequest
{
    /// <summary>
    /// Optional last message identifier to mark as read. When omitted, all unread messages from the other party are marked.
    /// </summary>
    public Guid? UpToMessageId { get; set; }
}

/// <summary>
/// A single chat message in a booking conversation.
/// </summary>
public sealed class ChatMessageResponse
{
    /// <summary>
    /// Message identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Booking identifier that owns the conversation.
    /// </summary>
    public Guid BookingId { get; init; }

    /// <summary>
    /// Identifier of the user who sent the message.
    /// </summary>
    public Guid SenderUserId { get; init; }

    /// <summary>
    /// Full name of the sender.
    /// </summary>
    public string SenderFullName { get; init; } = string.Empty;

    /// <summary>
    /// Plain-text message body. Null when the message only contains an attachment.
    /// </summary>
    public string? Body { get; init; }

    /// <summary>
    /// Attachment file identifier, when present.
    /// </summary>
    public Guid? FileId { get; init; }

    /// <summary>
    /// Original attachment file name, when present.
    /// </summary>
    public string? FileName { get; init; }

    /// <summary>
    /// Attachment content type, when present.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// UTC timestamp when the message was sent.
    /// </summary>
    public DateTime SentAt { get; init; }

    /// <summary>
    /// UTC timestamp when the other party read the message, if read.
    /// </summary>
    public DateTime? ReadAt { get; init; }
}

/// <summary>
/// Result of marking chat messages as read.
/// </summary>
public sealed class ChatReadResponse
{
    /// <summary>
    /// Booking identifier that owns the conversation.
    /// </summary>
    public Guid BookingId { get; init; }

    /// <summary>
    /// Identifiers of the messages that were marked as read.
    /// </summary>
    public IReadOnlyList<Guid> MessageIds { get; init; } = [];

    /// <summary>
    /// UTC timestamp when the messages were marked as read.
    /// </summary>
    public DateTime ReadAt { get; init; }

    /// <summary>
    /// Identifier of the user who marked the messages as read.
    /// </summary>
    public Guid ReadByUserId { get; init; }
}
