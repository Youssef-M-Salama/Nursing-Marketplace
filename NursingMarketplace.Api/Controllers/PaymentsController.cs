using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Payment checkout and history endpoints for authenticated users.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class PaymentsController(
    IPaymentService paymentService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Creates a pending payment for one of the signed-in client's bookings and returns provider checkout details.
    /// The amount is taken from the booking on the server.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Pending payment and checkout returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not a client.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found for this client.</response>
    /// <response code="409"><c>BOOKING_NOT_PAYABLE</c>, <c>PAYMENT_ALREADY_PAID</c>, or <c>PAYMENT_PROVIDER_NOT_CONFIGURED</c>: the booking cannot be paid.</response>
    /// <response code="503"><c>PAYMENT_PROVIDER_ERROR</c>: the payment provider request failed.</response>
    [HttpPost("bookings/{id:guid}/payments")]
    [Authorize(Roles = AppRoles.Client)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProblemResponseExample(409, "BOOKING_NOT_PAYABLE", "A cancelled booking cannot be paid.")]
    [ProblemResponseExample(409, "PAYMENT_ALREADY_PAID", "The booking has already been paid.")]
    [ProblemResponseExample(409, "PAYMENT_PROVIDER_NOT_CONFIGURED", "The configured payment provider is not available.")]
    [ProblemResponseExample(503, "PAYMENT_PROVIDER_ERROR", "The payment provider request failed.")]
    [ProducesResponseType(typeof(PaymentCheckoutResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreateBookingPayment(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await paymentService.CreateBookingPaymentAsync(
            userId,
            id,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Lists the signed-in user's own payments, newest first.
    /// </summary>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Payments returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    [HttpGet("payments")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProducesResponseType(
        typeof(PagedResponse<PaymentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await paymentService.GetMineAsync(
            userId,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists payments for one booking visible to its parties and administrators.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Booking payments returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="404"><c>BOOKING_NOT_FOUND</c>: the booking was not found or the caller is not a party.</response>
    [HttpGet("bookings/{id:guid}/payments")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(404, "BOOKING_NOT_FOUND", "The booking was not found.")]
    [ProducesResponseType(
        typeof(IReadOnlyList<PaymentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetForBooking(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await paymentService.GetForBookingAsync(
            userId,
            currentUser.Role ?? string.Empty,
            id,
            cancellationToken);

        return Ok(result);
    }
}
