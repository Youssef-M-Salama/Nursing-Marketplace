using System.Text.Json.Serialization;

namespace NursingMarketplace.Business.Dtos.Common;

/// <summary>
/// Standard error response returned for all non-success API results.
/// </summary>
public sealed class ProblemResponse
{
    /// <summary>
    /// URI identifying the HTTP status class.
    /// </summary>
    /// <example>https://httpstatuses.io/400</example>
    public string Type { get; init; } = string.Empty;

    /// <summary>
    /// Human-readable error title.
    /// </summary>
    /// <example>One or more validation errors occurred.</example>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// HTTP status code.
    /// </summary>
    /// <example>400</example>
    public int Status { get; init; }

    /// <summary>
    /// Stable machine-readable error code, for example <c>VALIDATION_ERROR</c> or <c>OTP_INVALID</c>.
    /// </summary>
    /// <example>VALIDATION_ERROR</example>
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// Optional additional error detail.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Detail { get; init; }

    /// <summary>
    /// Field-level errors keyed by request property name. Present for validation and conflict errors.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, string[]>? Errors { get; init; }
}
