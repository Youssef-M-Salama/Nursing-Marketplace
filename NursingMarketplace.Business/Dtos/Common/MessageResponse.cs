namespace NursingMarketplace.Business.Dtos.Common;

/// <summary>
/// Standard response for operations that only return a human-readable message.
/// </summary>
public sealed class MessageResponse
{
    /// <summary>
    /// Human-readable result message.
    /// </summary>
    /// <example>Verification successful.</example>
    public string Message { get; init; } = string.Empty;
}
