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
/// Eligible care request discovery for approved nurses.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.ApprovedNurse)]
[Route("api/v1/nurse/requests")]
public sealed class NurseRequestsController(
    ICareRequestService careRequestService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists care requests the signed-in approved nurse is eligible for.
    /// </summary>
    /// <param name="governorateId">Optional governorate filter.</param>
    /// <param name="serviceType">Optional service type filter.</param>
    /// <param name="specialtyId">Optional specialty filter.</param>
    /// <param name="from">Optional earliest start time (UTC).</param>
    /// <param name="to">Optional latest start time (UTC).</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Eligible care requests returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: a filter value is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    [HttpGet]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "governorateId", "serviceType", "specialtyId", "from" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<NurseCareRequestSummaryResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetEligible(
        [FromQuery] int? governorateId,
        [FromQuery] ServiceType? serviceType,
        [FromQuery] int? specialtyId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await careRequestService.GetEligibleAsync(
            userId,
            governorateId,
            serviceType,
            specialtyId,
            from,
            to,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns a care request's details to an eligible approved nurse. The street address and patient name are never returned.
    /// </summary>
    /// <param name="id">Care request identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Care request details returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    /// <response code="404"><c>REQUEST_NOT_FOUND</c>: the request was not found or the nurse is not eligible for it.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "REQUEST_NOT_FOUND", "The care request was not found.")]
    [ProducesResponseType(typeof(NurseCareRequestDetailResponse), StatusCodes.Status200OK)]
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

        var result = await careRequestService.GetForNurseAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }
}
