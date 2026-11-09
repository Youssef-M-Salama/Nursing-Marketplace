using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Admin-only management of governorates, cities, specialties, and services.
/// </summary>
[ApiController]
[Authorize(Policy = AppPolicies.RequireAdmin)]
[Route("api/v1/admin")]
public sealed class AdminReferenceController(
    IAdminReferenceService adminReferenceService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Lists every governorate, including inactive ones.
    /// </summary>
    /// <response code="200">Governorates returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet("governorates")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<AdminGovernorateResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetGovernorates(
        CancellationToken cancellationToken)
    {
        var result = await adminReferenceService.GetGovernoratesAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Activates or deactivates a governorate for gradual launch by area.
    /// </summary>
    /// <response code="200">Governorate status updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>GOVERNORATE_NOT_FOUND</c>: governorate was not found.</response>
    [HttpPatch("governorates/{id:int}/active")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "isActive" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "GOVERNORATE_NOT_FOUND", "The governorate was not found.")]
    [ProducesResponseType(
        typeof(AdminGovernorateResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetGovernorateActive(
        int id,
        SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.SetGovernorateActiveAsync(
            id,
            request.IsActive,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists cities, including inactive ones, optionally filtered by governorate.
    /// </summary>
    /// <response code="200">Cities returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the query string is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet("cities")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "governorateId" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<AdminCityResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCities(
        [FromQuery] int? governorateId,
        CancellationToken cancellationToken)
    {
        var result = await adminReferenceService.GetCitiesAsync(
            governorateId, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Activates or deactivates a city for gradual launch by area.
    /// </summary>
    /// <response code="200">City status updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>CITY_NOT_FOUND</c>: city was not found.</response>
    [HttpPatch("cities/{id:int}/active")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "isActive" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "CITY_NOT_FOUND", "The city was not found.")]
    [ProducesResponseType(typeof(AdminCityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCityActive(
        int id,
        SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.SetCityActiveAsync(
            id,
            request.IsActive,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists every specialty, including inactive ones.
    /// </summary>
    /// <response code="200">Specialties returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet("specialties")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<AdminSpecialtyResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSpecialties(
        CancellationToken cancellationToken)
    {
        var result = await adminReferenceService.GetSpecialtiesAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Creates a specialty.
    /// </summary>
    /// <response code="201">Specialty created.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="409"><c>SPECIALTY_EXISTS</c>: a specialty with the same English name already exists.</response>
    [HttpPost("specialties")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "nameAr", "nameEn", "description" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        409,
        "SPECIALTY_EXISTS",
        "A specialty with this English name already exists.")]
    [ProducesResponseType(
        typeof(AdminSpecialtyResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSpecialty(
        SpecialtyRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.CreateSpecialtyAsync(
            request, actorId, ipAddress, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Updates a specialty's names and description.
    /// </summary>
    /// <response code="200">Specialty updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>SPECIALTY_NOT_FOUND</c>: specialty was not found.</response>
    /// <response code="409"><c>SPECIALTY_EXISTS</c>: a specialty with the same English name already exists.</response>
    [HttpPut("specialties/{id:int}")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "nameAr", "nameEn", "description" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "SPECIALTY_NOT_FOUND", "The specialty was not found.")]
    [ProblemResponseExample(
        409,
        "SPECIALTY_EXISTS",
        "A specialty with this English name already exists.")]
    [ProducesResponseType(
        typeof(AdminSpecialtyResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateSpecialty(
        int id,
        SpecialtyRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.UpdateSpecialtyAsync(
            id, request, actorId, ipAddress, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Activates or deactivates a specialty.
    /// </summary>
    /// <response code="200">Specialty status updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>SPECIALTY_NOT_FOUND</c>: specialty was not found.</response>
    [HttpPatch("specialties/{id:int}/active")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "isActive" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "SPECIALTY_NOT_FOUND", "The specialty was not found.")]
    [ProducesResponseType(
        typeof(AdminSpecialtyResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetSpecialtyActive(
        int id,
        SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.SetSpecialtyActiveAsync(
            id,
            request.IsActive,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists every service, including inactive ones, with linked specialties.
    /// </summary>
    /// <response code="200">Services returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    [HttpGet("services")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<AdminServiceResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetServices(
        CancellationToken cancellationToken)
    {
        var result = await adminReferenceService.GetServicesAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Creates a service and links it to one or more specialties.
    /// </summary>
    /// <response code="201">Service created.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields or specialty identifiers are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="409"><c>SERVICE_EXISTS</c>: a service with the same English name already exists.</response>
    [HttpPost("services")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "nameAr", "nameEn", "description", "specialtyIds" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(409, "SERVICE_EXISTS", "A service with this English name already exists.")]
    [ProducesResponseType(
        typeof(AdminServiceResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateService(
        ServiceRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.CreateServiceAsync(
            request, actorId, ipAddress, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Updates a service and replaces its specialty links.
    /// </summary>
    /// <response code="200">Service updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields or specialty identifiers are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>SERVICE_NOT_FOUND</c>: service was not found.</response>
    /// <response code="409"><c>SERVICE_EXISTS</c>: a service with the same English name already exists.</response>
    [HttpPut("services/{id:int}")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "nameAr", "nameEn", "description", "specialtyIds" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "SERVICE_NOT_FOUND", "The service was not found.")]
    [ProblemResponseExample(409, "SERVICE_EXISTS", "A service with this English name already exists.")]
    [ProducesResponseType(
        typeof(AdminServiceResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateService(
        int id,
        ServiceRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.UpdateServiceAsync(
            id, request, actorId, ipAddress, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Activates or deactivates a service.
    /// </summary>
    /// <response code="200">Service status updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the request body is invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not an admin.</response>
    /// <response code="404"><c>SERVICE_NOT_FOUND</c>: service was not found.</response>
    [HttpPatch("services/{id:int}/active")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "isActive" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "SERVICE_NOT_FOUND", "The service was not found.")]
    [ProducesResponseType(
        typeof(AdminServiceResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetServiceActive(
        int id,
        SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorId)
        {
            return ProblemResults.Unauthorized();
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await adminReferenceService.SetServiceActiveAsync(
            id,
            request.IsActive,
            actorId,
            ipAddress,
            cancellationToken);

        return Ok(result);
    }
}
