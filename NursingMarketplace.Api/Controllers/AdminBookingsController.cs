using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Administrative booking review endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/bookings")]
public sealed class AdminBookingsController(
    IBookingService bookingService) : ControllerBase
{
    /// <summary>
    /// Lists bookings flagged for review after a nurse suspension.
    /// </summary>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Flagged bookings returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: the authenticated user is not an administrator.</response>
    [HttpGet("flagged")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<FlaggedBookingResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetFlagged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await bookingService.GetFlaggedAsync(
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }
}
