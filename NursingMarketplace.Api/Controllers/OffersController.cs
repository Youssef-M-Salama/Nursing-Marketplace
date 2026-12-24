using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Offers submitted by nurses and reviewed by the owning client.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class OffersController(
    IOfferService offerService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Submits an offer on an eligible care request. Quota is consumed atomically.
    /// </summary>
    /// <param name="requestId">Care request identifier.</param>
    /// <param name="request">Offer details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Offer submitted in Active status.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more offer fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the user is not an approved nurse or is not eligible for the request.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the care request was not found.</response>
    /// <response code="409"><c>OFFER_DUPLICATE</c>, <c>QUOTA_EXCEEDED</c>, <c>REQUEST_CLOSED</c>, or <c>NOT_AVAILABLE</c>: the offer cannot be submitted.</response>
    [HttpPost("requests/{requestId:guid}/offers")]
    [Authorize(Policy = AppPolicies.ApprovedNurse)]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "price", "pricingUnit", "availabilityNote", "intro", "notes" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(403, "GENDER_MISMATCH", "This request does not match the nurse's gender rule.")]
    [ProblemResponseExample(403, "AREA_NOT_COVERED", "The nurse does not cover the request area.")]
    [ProblemResponseExample(403, "NOT_QUALIFIED", "The nurse is not qualified for this request.")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProblemResponseExample(409, "OFFER_DUPLICATE", "The nurse already has an active offer on this care request.")]
    [ProblemResponseExample(409, "QUOTA_EXCEEDED", "The offer quota for the current period has been reached.")]
    [ProblemResponseExample(409, "REQUEST_CLOSED", "The care request is no longer open.")]
    [ProblemResponseExample(409, "NOT_AVAILABLE", "The nurse is not available for the requested time.")]
    [ProducesResponseType(typeof(OfferResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(
        Guid requestId,
        CreateOfferRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.SubmitAsync(
            userId,
            requestId,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Updates one of the signed-in nurse's active offers.
    /// </summary>
    /// <param name="id">Offer identifier.</param>
    /// <param name="request">Updated offer details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Offer updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more offer fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>OFFER_NOT_FOUND</c>: the offer was not found.</response>
    /// <response code="409"><c>OFFER_NOT_ACTIVE</c>: only active offers can be edited.</response>
    [HttpPut("offers/{id:guid}")]
    [Authorize(Policy = AppPolicies.ApprovedNurse)]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "price", "pricingUnit", "availabilityNote", "intro", "notes" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "OFFER_NOT_FOUND", "The offer was not found.")]
    [ProblemResponseExample(409, "OFFER_NOT_ACTIVE", "Only active offers can be changed.")]
    [ProducesResponseType(typeof(OfferResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateOfferRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.UpdateAsync(
            userId,
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Withdraws one of the signed-in nurse's active offers. Quota is not refunded unless configured.
    /// </summary>
    /// <param name="id">Offer identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Offer withdrawn.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>OFFER_NOT_FOUND</c>: the offer was not found.</response>
    /// <response code="409"><c>OFFER_NOT_ACTIVE</c>: only active offers can be withdrawn.</response>
    [HttpPost("offers/{id:guid}/withdraw")]
    [Authorize(Policy = AppPolicies.ApprovedNurse)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "OFFER_NOT_FOUND", "The offer was not found.")]
    [ProblemResponseExample(409, "OFFER_NOT_ACTIVE", "Only active offers can be changed.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Withdraw(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.WithdrawAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists offers on one of the signed-in client's care requests for comparison.
    /// </summary>
    /// <param name="requestId">Care request identifier.</param>
    /// <param name="sort">Sort order: Price (default), Rating, or Experience.</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Offers returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the sort value is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the care request was not found.</response>
    [HttpGet("requests/{requestId:guid}/offers")]
    [Authorize(Roles = AppRoles.Client)]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "sort" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProducesResponseType(
        typeof(PagedResponse<ClientOfferResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetForRequest(
        Guid requestId,
        [FromQuery] OfferSort? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.GetForRequestAsync(
            userId,
            requestId,
            sort,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Rejects an active offer on one of the signed-in client's care requests.
    /// </summary>
    /// <param name="id">Offer identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Offer rejected.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>OFFER_NOT_FOUND</c>: the offer was not found.</response>
    /// <response code="409"><c>OFFER_NOT_ACTIVE</c>: only active offers can be rejected.</response>
    [HttpPost("offers/{id:guid}/reject")]
    [Authorize(Roles = AppRoles.Client)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "OFFER_NOT_FOUND", "The offer was not found.")]
    [ProblemResponseExample(409, "OFFER_NOT_ACTIVE", "Only active offers can be changed.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.RejectAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Accepts an active offer on one of the signed-in client's open care requests and creates the booking atomically.
    /// </summary>
    /// <param name="id">Offer identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Offer accepted and booking created.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>, <c>NURSE_NOT_APPROVED</c>, <c>GENDER_MISMATCH</c>, <c>AREA_NOT_COVERED</c>, or <c>NOT_QUALIFIED</c>: the user is not a client or the nurse is no longer eligible.</response>
    /// <response code="404"><c>OFFER_NOT_FOUND</c>: the offer was not found.</response>
    /// <response code="409"><c>OFFER_NOT_ACTIVE</c>, <c>REQUEST_CLOSED</c>, <c>NOT_AVAILABLE</c>, or <c>BOOKING_OVERLAP</c>: the offer cannot be accepted.</response>
    [HttpPost("offers/{id:guid}/accept")]
    [Authorize(Roles = AppRoles.Client)]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(403, "NURSE_NOT_APPROVED", "Only approved nurses can perform this action.")]
    [ProblemResponseExample(403, "GENDER_MISMATCH", "This request does not match the nurse's gender rule.")]
    [ProblemResponseExample(403, "AREA_NOT_COVERED", "The nurse does not cover the request area.")]
    [ProblemResponseExample(403, "NOT_QUALIFIED", "The nurse is not qualified for this request.")]
    [ProblemResponseExample(404, "OFFER_NOT_FOUND", "The offer was not found.")]
    [ProblemResponseExample(409, "OFFER_NOT_ACTIVE", "Only active offers can be changed.")]
    [ProblemResponseExample(409, "REQUEST_CLOSED", "The care request is no longer open.")]
    [ProblemResponseExample(409, "NOT_AVAILABLE", "The nurse is not available for the requested time.")]
    [ProblemResponseExample(409, "BOOKING_OVERLAP", "The nurse already has an overlapping booking.")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Accept(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.AcceptAsync(
            userId,
            id,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }
}
