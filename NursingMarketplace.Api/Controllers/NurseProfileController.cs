using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Nurse;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Nurse self-service profile, services, rates, availability, and documents.
/// </summary>
[ApiController]
[Authorize(Roles = AppRoles.Nurse)]
[Route("api/v1/nurse/profile")]
public sealed class NurseProfileController(
    INurseProfileService nurseProfileService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Creates the signed-in nurse's profile in Draft status.
    /// </summary>
    /// <response code="201">Profile created.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="409"><c>NURSE_PROFILE_EXISTS</c>: the nurse already has a profile.</response>
    [HttpPost]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "gender",
            "specialtyId",
            "governorateId",
            "experienceYears",
            "birthDate",
            "education",
            "bio",
            "profilePictureFileId"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        409,
        "NURSE_PROFILE_EXISTS",
        "A nurse profile already exists for this account.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        NurseProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.CreateAsync(
            userId,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Returns the signed-in nurse's full profile.
    /// </summary>
    /// <response code="200">Profile returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpGet]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.GetAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Updates the signed-in nurse's profile. Sensitive edits on an approved profile move it to UnderReview.
    /// </summary>
    /// <response code="200">Profile updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpPut]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "gender",
            "specialtyId",
            "governorateId",
            "experienceYears",
            "birthDate",
            "education",
            "bio",
            "profilePictureFileId"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        NurseProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.UpdateAsync(
            userId,
            request,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Replaces the services offered by the nurse.
    /// </summary>
    /// <response code="200">Services replaced.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: service identifiers are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpPut("services")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "serviceIds" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplaceServices(
        NurseServicesRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.ReplaceServicesAsync(
            userId,
            request.ServiceIds,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Replaces the cities covered by the nurse.
    /// </summary>
    /// <response code="200">Service areas replaced.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: city identifiers are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpPut("areas")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "cityIds" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplaceAreas(
        NurseAreasRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.ReplaceAreasAsync(
            userId,
            request.CityIds,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Replaces the nurse's rate cards.
    /// </summary>
    /// <response code="200">Rates replaced.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: rate values are invalid or duplicated.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpPut("rates")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "rates",
            "rates[0].serviceType",
            "rates[0].pricingUnit",
            "rates[0].price"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplaceRates(
        NurseRatesRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.ReplaceRatesAsync(
            userId,
            request.Rates,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Replaces the nurse's weekly availability.
    /// </summary>
    /// <response code="200">Availability replaced.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: slots are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpPut("availability")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "slots",
            "slots[0].dayOfWeek",
            "slots[0].endTime"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplaceAvailability(
        NurseAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.ReplaceAvailabilityAsync(
            userId,
            request.Slots,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Attaches an uploaded file to the profile as a document.
    /// </summary>
    /// <response code="201">Document attached.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: document fields or file are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpPost("documents")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "type", "title", "expiryDate", "fileId" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(typeof(NurseDocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddDocument(
        NurseDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.AddDocumentAsync(
            userId,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Lists the nurse's uploaded documents.
    /// </summary>
    /// <response code="200">Documents returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    [HttpGet("documents")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProducesResponseType(
        typeof(IReadOnlyList<NurseDocumentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocuments(
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.GetDocumentsAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Deletes a document from the nurse profile.
    /// </summary>
    /// <response code="204">Document deleted.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_DOCUMENT_NOT_FOUND</c> or <c>NURSE_PROFILE_NOT_FOUND</c>.</response>
    [HttpDelete("documents/{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(404, "NURSE_DOCUMENT_NOT_FOUND", "The document was not found.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        await nurseProfileService.DeleteDocumentAsync(
            userId,
            id,
            cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Submits the profile for admin review.
    /// </summary>
    /// <response code="200">Profile submitted and status changed to Pending.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: required profile details or license are missing.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a nurse.</response>
    /// <response code="404"><c>NURSE_PROFILE_NOT_FOUND</c>: the nurse has no profile yet.</response>
    /// <response code="409"><c>NURSE_INVALID_STATUS</c>: the profile cannot be submitted from its current status.</response>
    [HttpPost("submit")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "gender", "specialtyId", "governorateId", "documents" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(404, "NURSE_PROFILE_NOT_FOUND", "The nurse profile was not found.")]
    [ProblemResponseExample(
        409,
        "NURSE_INVALID_STATUS",
        "A nurse profile with status 'Pending' cannot submit the profile.")]
    [ProducesResponseType(typeof(NurseProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await nurseProfileService.SubmitAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }
}
