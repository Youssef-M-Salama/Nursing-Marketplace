using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Client-managed patient profiles and their medical documents.
/// </summary>
[ApiController]
[Authorize(Roles = AppRoles.Client)]
[Route("api/v1/patients")]
public sealed class PatientsController(
    IPatientService patientService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Creates a patient profile for the signed-in client.
    /// </summary>
    /// <response code="201">Patient profile created.</response>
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
            "fullName",
            "gender",
            "birthDate",
            "relation",
            "careNotes",
            "consentGiven"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(typeof(PatientProfileResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        CreatePatientRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await patientService.CreateAsync(
            userId,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Lists the signed-in client's active patient profiles.
    /// </summary>
    /// <response code="200">Patient profiles returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    [HttpGet]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProducesResponseType(
        typeof(IReadOnlyList<PatientProfileResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await patientService.GetMineAsync(userId, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns one of the signed-in client's patient profiles.
    /// </summary>
    /// <param name="id">Patient profile identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Patient profile returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>PATIENT_PROFILE_NOT_FOUND</c>: the patient profile was not found.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        404,
        "PATIENT_PROFILE_NOT_FOUND",
        "The patient profile was not found.")]
    [ProducesResponseType(typeof(PatientProfileResponse), StatusCodes.Status200OK)]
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

        var result = await patientService.GetAsync(userId, id, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Updates one of the signed-in client's patient profiles.
    /// </summary>
    /// <param name="id">Patient profile identifier.</param>
    /// <param name="request">Updated patient fields.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Patient profile updated.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: one or more request fields are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>PATIENT_PROFILE_NOT_FOUND</c>: the patient profile was not found.</response>
    [HttpPut("{id:guid}")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[]
        {
            "fullName",
            "gender",
            "birthDate",
            "relation",
            "careNotes"
        })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        404,
        "PATIENT_PROFILE_NOT_FOUND",
        "The patient profile was not found.")]
    [ProducesResponseType(typeof(PatientProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdatePatientRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await patientService.UpdateAsync(
            userId,
            id,
            request,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Archives one of the signed-in client's patient profiles.
    /// </summary>
    /// <param name="id">Patient profile identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="204">Patient profile archived.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>PATIENT_PROFILE_NOT_FOUND</c>: the patient profile was not found.</response>
    [HttpDelete("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        404,
        "PATIENT_PROFILE_NOT_FOUND",
        "The patient profile was not found.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Archive(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        await patientService.ArchiveAsync(userId, id, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Attaches an uploaded medical file to one of the client's patient profiles.
    /// </summary>
    /// <param name="id">Patient profile identifier.</param>
    /// <param name="request">Document attachment details.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="201">Document attached.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: document fields or file are invalid.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>PATIENT_PROFILE_NOT_FOUND</c>: the patient profile was not found.</response>
    [HttpPost("{id:guid}/documents")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "fileId", "title" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        404,
        "PATIENT_PROFILE_NOT_FOUND",
        "The patient profile was not found.")]
    [ProducesResponseType(typeof(PatientDocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddDocument(
        Guid id,
        PatientDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await patientService.AddDocumentAsync(
            userId,
            id,
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Lists the documents attached to one of the client's patient profiles.
    /// </summary>
    /// <param name="id">Patient profile identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">Documents returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>PATIENT_PROFILE_NOT_FOUND</c>: the patient profile was not found.</response>
    [HttpGet("{id:guid}/documents")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        404,
        "PATIENT_PROFILE_NOT_FOUND",
        "The patient profile was not found.")]
    [ProducesResponseType(
        typeof(IReadOnlyList<PatientDocumentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocuments(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var result = await patientService.GetDocumentsAsync(
            userId,
            id,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Deletes a document from one of the client's patient profiles.
    /// </summary>
    /// <param name="id">Patient profile identifier.</param>
    /// <param name="documentId">Patient document identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="204">Document deleted.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FORBIDDEN</c>: authenticated user is not a client.</response>
    /// <response code="404"><c>PATIENT_PROFILE_NOT_FOUND</c> or <c>PATIENT_DOCUMENT_NOT_FOUND</c>.</response>
    [HttpDelete("{id:guid}/documents/{documentId:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FORBIDDEN", "Forbidden")]
    [ProblemResponseExample(
        404,
        "PATIENT_PROFILE_NOT_FOUND",
        "The patient profile was not found.")]
    [ProblemResponseExample(
        404,
        "PATIENT_DOCUMENT_NOT_FOUND",
        "The patient document was not found.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDocument(
        Guid id,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        await patientService.DeleteDocumentAsync(
            userId,
            id,
            documentId,
            cancellationToken);

        return NoContent();
    }
}
