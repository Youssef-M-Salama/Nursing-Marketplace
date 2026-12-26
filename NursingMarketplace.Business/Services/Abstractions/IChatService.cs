using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Common;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IChatService
{
    Task<PagedResponse<ChatMessageResponse>> GetMessagesAsync(
        Guid userId,
        Guid bookingId,
        Guid? beforeMessageId,
        int limit,
        CancellationToken cancellationToken = default);

    Task<ChatMessageResponse> SendMessageAsync(
        Guid userId,
        Guid bookingId,
        SendMessageRequest request,
        CancellationToken cancellationToken = default);

    Task<ChatReadResponse> MarkReadAsync(
        Guid userId,
        Guid bookingId,
        MarkChatReadRequest request,
        CancellationToken cancellationToken = default);

    Task EnsureCanAccessAsync(
        Guid userId,
        Guid bookingId,
        CancellationToken cancellationToken = default);
}
