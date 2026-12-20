using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Offer;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Offers submitted by the signed-in approved nurse.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.ApprovedNurse)]
[Route("api/v1/nurse/offers")]
public sealed class NurseOffersController(
    IOfferService offerService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists the signed-in nurse's offers, optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional offer status filter.</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Offers returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the status filter is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an approved nurse.</response>
    [HttpGet]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "status" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<NurseOfferResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine(
        [FromQuery] OfferStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await offerService.GetMineAsync(
            userId,
            status,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }
}
