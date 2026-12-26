using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Chat;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Booking chat endpoints for the booking parties.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/bookings")]
public sealed class ChatController(
    IChatService chatService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists messages for a booking, newest first, with an optional cursor for older messages.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="before">Optional message identifier used as a page cursor for older messages.</param>
    /// <param name="limit">Maximum number of messages to return. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Messages returned newest first.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c> or <c>CHAT_FORBIDDEN</c>: the user is not a client/nurse or is not a party to the booking.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c> or <c>MESSAGE_NOT_FOUND</c>: the booking or cursor message was not found.</response>
    [HttpGet("{id:guid}/messages")]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Nurse)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(403, "CHAT_FORBIDDEN", "Only the booking parties can access this chat.")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(404, "MESSAGE_NOT_FOUND", "The message was not found.")]
    [ProducesResponseType(
        typeof(PagedResponse<ChatMessageResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMessages(
        Guid id,
        [FromQuery] Guid? before,
        [FromQuery] int limit = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await chatService.GetMessagesAsync(
            userId,
            id,
            before,
            limit,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Sends a chat message with an optional text body and/or chat attachment.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="request">Message body and optional attachment file identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Message sent.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the body is missing or too long, or the attachment is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c> or <c>CHAT_FORBIDDEN</c>: the user is not a client/nurse or is not a party to the booking.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found.</response>
    /// <response code="409"><c>CHAT_READ_ONLY</c>: chat is read-only after the configured period following booking closure.</response>
    [HttpPost("{id:guid}/messages")]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Nurse)]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "body", "fileId" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(403, "CHAT_FORBIDDEN", "Only the booking parties can access this chat.")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(409, "CHAT_READ_ONLY", "Chat is read-only after the booking is closed.")]
    [ProducesResponseType(typeof(ChatMessageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendMessage(
        Guid id,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await chatService.SendMessageAsync(
            userId,
            id,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Marks messages from the other booking party as read, optionally up to a cursor message.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="request">Optional read cursor.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Messages marked as read.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c> or <c>CHAT_FORBIDDEN</c>: the user is not a client/nurse or is not a party to the booking.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c> or <c>MESSAGE_NOT_FOUND</c>: the booking or cursor message was not found.</response>
    [HttpPost("{id:guid}/messages/read")]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Nurse)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(403, "CHAT_FORBIDDEN", "Only the booking parties can access this chat.")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(404, "MESSAGE_NOT_FOUND", "The message was not found.")]
    [ProducesResponseType(typeof(ChatReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(
        Guid id,
        [FromBody] MarkChatReadRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await chatService.MarkReadAsync(
            userId,
            id,
            request,
            cancellationToken);

        return Ok(result);
    }
}
