using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Request;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Care requests published by the signed-in client.
/// </summary>
[ApiController]
[Authorize(Roles = AppRoles.Client)]
[Route("api/v1/requests")]
public sealed class RequestsController(
    ICareRequestService careRequestService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Publishes a care request for one of the signed-in client's patients.
    /// </summary>
    /// <param name="request">Care request details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Care request published in Open status.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    [HttpPost]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "patientProfileId",
            "serviceType",
            "specialtyId",
            "serviceId",
            "requiredQualifications",
            "governorateId",
            "cityId",
            "addressLine",
            "latitude",
            "longitude",
            "startAt",
            "endAt",
            "scheduleNotes",
            "budget",
            "instructions"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(typeof(CareRequestResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        CreateCareRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.CreateAsync(
            userId,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Lists the signed-in client's care requests, optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional request status filter.</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Care requests returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the status filter is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    [HttpGet]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "status" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<CareRequestSummaryResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine(
        [FromQuery] RequestStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.GetMineAsync(
            userId,
            status,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns one of the signed-in client's care requests.
    /// </summary>
    /// <param name="id">Care request identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Care request returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the care request was not found.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProducesResponseType(typeof(CareRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.GetAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Updates one of the signed-in client's open care requests.
    /// </summary>
    /// <param name="id">Care request identifier.</param>
    /// <param name="request">Updated care request details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Care request updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the care request was not found.</response>
    /// <response code="409"><c>REQUEST_NOT_OPEN</c>: only open requests can be edited.</response>
    [HttpPut("{id:guid}")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "serviceType",
            "specialtyId",
            "serviceId",
            "requiredQualifications",
            "governorateId",
            "cityId",
            "addressLine",
            "latitude",
            "longitude",
            "startAt",
            "endAt",
            "scheduleNotes",
            "budget",
            "instructions"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProblemResponseExample(
        409,
        "REQUEST_NOT_OPEN",
        "Only open care requests can be edited.")]
    [ProducesResponseType(typeof(CareRequestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateCareRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.UpdateAsync(
            userId,
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Cancels one of the signed-in client's open care requests.
    /// </summary>
    /// <param name="id">Care request identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Care request cancelled.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the care request was not found.</response>
    /// <response code="409"><c>REQUEST_NOT_OPEN</c>: only open requests can be cancelled.</response>
    [HttpPost("{id:guid}/cancel")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProblemResponseExample(
        409,
        "REQUEST_NOT_OPEN",
        "Only open care requests can be cancelled.")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.CancelAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Attaches an uploaded supporting file to one of the client's open care requests.
    /// </summary>
    /// <param name="id">Care request identifier.</param>
    /// <param name="request">Document attachment details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Document attached.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the file is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the care request was not found.</response>
    /// <response code="409"><c>REQUEST_NOT_OPEN</c>: only open requests can receive documents.</response>
    [HttpPost("{id:guid}/documents")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "fileId" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProblemResponseExample(
        409,
        "REQUEST_NOT_OPEN",
        "Only open care requests can receive documents.")]
    [ProducesResponseType(typeof(CareRequestDocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddDocument(
        Guid id,
        CareRequestDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.AddDocumentAsync(
            userId,
            id,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }
}
