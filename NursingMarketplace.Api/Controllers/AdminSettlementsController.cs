using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Payment;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only nurse settlement tracking endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin/settlements")]
public sealed class AdminSettlementsController(
    ISettlementService settlementService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists nurse settlements, optionally filtered by status.
    /// </summary>
    /// <param name="status">Optional settlement status filter: Pending or Paid.</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20, maximum 50.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Settlements returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the status filter is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "status" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(PagedResponse<SettlementResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(
        [FromQuery] SettlementStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await settlementService.GetAsync(
            status,
            page,
            pageSize,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Marks a pending settlement as paid with a payout reference.
    /// </summary>
    /// <param name="id">Settlement identifier.</param>
    /// <param name="request">Payout reference.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Settlement marked paid.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the payout reference is missing or invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>SETTLEMENT_NOT_FOUND</c>: the settlement was not found.</response>
    /// <response code="409"><c>SETTLEMENT_ALREADY_PAID</c>: the settlement is already paid.</response>
    [HttpPost("{id:guid}/mark-paid")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "payoutReference" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "SETTLEMENT_NOT_FOUND", "The settlement was not found.")]
    [ProblemResponseExample(409, "SETTLEMENT_ALREADY_PAID", "The settlement has already been marked as paid.")]
    [ProducesResponseType(typeof(SettlementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkPaid(
        Guid id,
        MarkSettlementPaidRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await settlementService.MarkPaidAsync(
            id,
            request,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }
}
