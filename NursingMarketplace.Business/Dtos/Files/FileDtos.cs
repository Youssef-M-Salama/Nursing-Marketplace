using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Dtos.Files;

/// <summary>
/// Upload payload passed by the API layer to the file service.
/// </summary>
public sealed class FileUploadRequest
{
    /// <summary>
    /// File content stream.
    /// </summary>
    public required Stream Content { get; init; }

    /// <summary>
    /// Original client file name.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// Client-declared content type. The stored value is derived from the file signature.
    /// </summary>
    public required string ContentType { get; init; }

    /// <summary>
    /// Declared length of the file in bytes.
    /// </summary>
    public long Length { get; init; }

    /// <summary>
    /// Intended use of the file.
    /// </summary>
    public FilePurpose Purpose { get; init; }
}

/// <summary>
/// Metadata returned after a successful upload.
/// </summary>
public sealed class FileUploadResponse
{
    /// <summary>
    /// File identifier.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Intended use of the file.
    /// </summary>
    public FilePurpose Purpose { get; init; }

    /// <summary>
    /// Original file name.
    /// </summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>
    /// Stored content type.
    /// </summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long SizeBytes { get; init; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// A file stream prepared for download by the API layer.
/// </summary>
public sealed class FileDownloadResult : IAsyncDisposable
{
    /// <summary>
    /// Readable file stream.
    /// </summary>
    public required Stream Content { get; init; }

    /// <summary>
    /// Original file name.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// Stored content type.
    /// </summary>
    public required string ContentType { get; init; }

    public ValueTask DisposeAsync() => Content.DisposeAsync();
}
