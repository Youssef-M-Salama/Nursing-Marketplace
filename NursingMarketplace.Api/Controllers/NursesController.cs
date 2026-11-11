using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Anonymous access to approved nurse profiles.
/// </summary>
[ApiController]
[Route("api/v1/nurses")]
public sealed class NursesController(
    INurseDirectoryService nurseDirectoryService) : ControllerBase
{
    /// <summary>
    /// Returns the public profile of an approved nurse. Contact details and documents are never included.
    /// </summary>
    /// <param name="id">Nurse profile identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Public nurse profile returned.</response>
    /// <response code="404"><c>NURSE_NOT_FOUND</c>: the nurse profile was not found or is not approved.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(404, "NURSE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(
        typeof(PublicNurseProfileResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await nurseDirectoryService.GetPublicProfileAsync(
            id,
            cancellationToken);

        return Ok(result);
    }
}
