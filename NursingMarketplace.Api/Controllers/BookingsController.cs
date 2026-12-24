using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Booking lifecycle endpoints for the client, nurse, and administrators.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/bookings")]
public sealed class BookingsController(
    IBookingService bookingService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists the signed-in client's or nurse's bookings, optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional booking status filter.</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Bookings returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the status filter is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not a client or nurse.</response>
    [HttpGet]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Nurse)]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "status" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<BookingSummaryResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine(
        [FromQuery] BookingStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await bookingService.GetMineAsync(
            userId,
            currentUser.Role ?? string.Empty,
            status,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Opens one booking visible to its parties and administrators, including the full address and patient details.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Booking returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found or the caller is not a party.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await bookingService.GetAsync(
            userId,
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Marks one of the signed-in nurse's confirmed bookings as in progress.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Booking started.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not a nurse.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found for this nurse.</response>
    /// <response code="409"><c>INVALID_BOOKING_TRANSITION</c> or <c>BOOKING_CONFLICT</c>: only confirmed bookings can be started.</response>
    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = AppRoles.Nurse)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(409, "INVALID_BOOKING_TRANSITION", "The booking cannot transition from its current status.")]
    [ProblemResponseExample(409, "BOOKING_CONFLICT", "The booking was changed by another request.")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await bookingService.StartAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Confirms completion of an in-progress booking as a client or nurse.
    /// A client confirmation, both confirmations, or the auto-confirm job completes the booking.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Completion confirmation recorded.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not a client or nurse.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found for this party.</response>
    /// <response code="409"><c>INVALID_BOOKING_TRANSITION</c> or <c>BOOKING_CONFLICT</c>: only in-progress bookings can be confirmed.</response>
    [HttpPost("{id:guid}/confirm-completion")]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Nurse)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(409, "INVALID_BOOKING_TRANSITION", "The booking cannot transition from its current status.")]
    [ProblemResponseExample(409, "BOOKING_CONFLICT", "The booking was changed by another request.")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmCompletion(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await bookingService.ConfirmCompletionAsync(
            userId,
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Cancels a booking with a reason. Parties can cancel confirmed bookings; administrators can also cancel in-progress bookings.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="request">Cancellation reason.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Booking cancelled.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the cancellation reason is missing or invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not a client, nurse, or administrator.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found for this party.</response>
    /// <response code="409"><c>INVALID_BOOKING_TRANSITION</c> or <c>BOOKING_CONFLICT</c>: the booking cannot be cancelled in its current status.</response>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Nurse + "," + AppRoles.Admin)]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "reason" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(409, "INVALID_BOOKING_TRANSITION", "The booking cannot transition from its current status.")]
    [ProblemResponseExample(409, "BOOKING_CONFLICT", "The booking was changed by another request.")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody] CancelBookingRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await bookingService.CancelAsync(
            userId,
            currentUser.Role ?? string.Empty,
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists the patient's medical documents for the signed-in nurse's own booking.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Patient documents returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not a nurse.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found for this nurse.</response>
    [HttpGet("{id:guid}/patient-documents")]
    [Authorize(Roles = AppRoles.Nurse)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProducesResponseType(
        typeof(IReadOnlyList<PatientDocumentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPatientDocuments(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await bookingService.GetPatientDocumentsAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }
}
