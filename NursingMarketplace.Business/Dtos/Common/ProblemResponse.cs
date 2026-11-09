using System.Text.Json.Serialization;

namespace NursingMarketplace.Business.Dtos.Common;

/// <summary>
/// Standard error response returned for all non-success API results.
/// </summary>
/// <remarks>
/// The <c>code</c> value is operation-specific. Refer to each endpoint's documented
/// response examples instead of assuming a single global error code.
/// </remarks>
public sealed class ProblemResponse
{
    /// <summary>
    /// URI identifying the HTTP status class, for example
    /// <c>https://httpstatuses.io/400</c>.
    /// </summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// Human-readable error title. The value is specific to the failure.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// HTTP status code.
    /// </summary>
    public int Status { get; init; }

    /// <summary>
    /// Stable machine-readable error code for this operation, such as
    /// <c>VALIDATION_ERROR</c>, <c>OTP_INVALID</c>, or <c>USER_NOT_FOUND</c>.
    /// </summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// Optional additional error detail when available.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Detail { get; init; }

    /// <summary>
    /// Field-level errors keyed by request property name. Present for validation and conflict errors.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, string[]>? Errors { get; init; }
}
