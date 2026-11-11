using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NursingMarketplace.Api.Models;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Api.Validation;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Files;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Api.Controllers;

/// <summary>
/// Private file upload and download endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/files")]
public sealed class FilesController(
    IFileService fileService,
    ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Uploads a PDF, JPG, or PNG file up to 10 MB and returns its identifier.
    /// </summary>
    /// <response code="201">File uploaded.</response>
    /// <response code="400"><c>VALIDATION_ERROR</c>: the file is missing, too large, or has an unsupported type.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProblemResponseExample(
        400,
        "VALIDATION_ERROR",
        "One or more validation errors occurred.",
        Fields = new[] { "file", "purpose" })]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProducesResponseType(typeof(FileUploadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Upload(
        [FromForm] FileUploadForm form,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        if (form.File is null)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["file"] = ["A file is required."]
                });
        }

        await using var stream = form.File.OpenReadStream();

        var result = await fileService.UploadAsync(
            userId,
            new FileUploadRequest
            {
                Content = stream,
                FileName = form.File.FileName,
                ContentType = form.File.ContentType,
                Length = form.File.Length,
                Purpose = form.Purpose
            },
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>
    /// Downloads a file when the caller owns it or is an administrator.
    /// </summary>
    /// <param name="id">File identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <response code="200">File stream returned.</response>
    /// <response code="401"><c>UNAUTHORIZED</c>: access token is missing or invalid.</response>
    /// <response code="403"><c>FILE_FORBIDDEN</c>: the caller does not own the file and is not an administrator.</response>
    /// <response code="404"><c>FILE_NOT_FOUND</c>: the file was not found.</response>
    [HttpGet("{id:guid}")]
    [ProblemResponseExample(401, "UNAUTHORIZED", "Unauthorized")]
    [ProblemResponseExample(403, "FILE_FORBIDDEN", "You are not allowed to access this file.")]
    [ProblemResponseExample(404, "FILE_NOT_FOUND", "The file was not found.")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return ProblemResults.Unauthorized();
        }

        var isAdmin = string.Equals(
            currentUser.Role,
            AppRoles.Admin,
            StringComparison.OrdinalIgnoreCase);

        var result = await fileService.DownloadAsync(
            id,
            userId,
            isAdmin,
            cancellationToken);

        return File(
            result.Content,
            result.ContentType,
            result.FileName,
            enableRangeProcessing: true);
    }
}
