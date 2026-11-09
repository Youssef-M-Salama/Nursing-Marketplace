using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Reference;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Anonymous reference-data endpoints used by client and nurse onboarding.
/// </summary>
[ApiController]
[Route("api/v1/reference")]
public sealed class ReferenceController(
    IReferenceService referenceService) : ControllerBase
{
    /// <summary>
    /// Lists active governorates ordered by English name.
    /// </summary>
    /// <response code="200">Active governorates returned.</response>
    [HttpGet("governorates")]
    [ProducesResponseType(
        typeof(IReadOnlyList<GovernorateResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGovernorates(
        CancellationToken cancellationToken)
    {
        var result = await referenceService.GetGovernoratesAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists active cities of a governorate.
    /// </summary>
    /// <response code="200">Active cities returned.</response>
    /// <response code="404"><c>GOVERNORATE_NOT_FOUND</c>: the governorate was not found or is inactive.</response>
    [HttpGet("governorates/{id:int}/cities")]
    [ProblemResponseExample(404, "GOVERNORATE_NOT_FOUND", "The governorate was not found.")]
    [ProducesResponseType(
        typeof(IReadOnlyList<CityResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCities(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await referenceService.GetCitiesAsync(
            id, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists active nursing specialties ordered by English name.
    /// </summary>
    /// <response code="200">Active specialties returned.</response>
    [HttpGet("specialties")]
    [ProducesResponseType(
        typeof(IReadOnlyList<SpecialtyResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpecialties(
        CancellationToken cancellationToken)
    {
        var result = await referenceService.GetSpecialtiesAsync(
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists active services, optionally filtered by specialty.
    /// </summary>
    /// <param name="specialtyId">Optional active specialty identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Active services returned.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the query string is invalid.</response>
    /// <response code="404"><c>SPECIALTY_NOT_FOUND</c>: the requested specialty was not found or is inactive.</response>
    [HttpGet("services")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "specialtyId" })]
    [ProblemResponseExample(404, "SPECIALTY_NOT_FOUND", "The specialty was not found.")]
    [ProducesResponseType(
        typeof(IReadOnlyList<ServiceResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetServices(
        [FromQuery] int? specialtyId,
        CancellationToken cancellationToken)
    {
        var result = await referenceService.GetServicesAsync(
            specialtyId, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists the supported service type values.
    /// </summary>
    /// <response code="200">Service types returned.</response>
    [HttpGet("service-types")]
    [ProducesResponseType(
        typeof(IReadOnlyList<ServiceType>),
        StatusCodes.Status200OK)]
    public IActionResult GetServiceTypes()
    {
        var result = referenceService.GetServiceTypes();

        return Ok(result);
    }
}
