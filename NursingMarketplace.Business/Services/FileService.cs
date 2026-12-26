using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Files;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Options;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class FileService(
    ApplicationDbContext db,
    IFileStorage storage,
    IClock clock,
    IOptions<FileStorageOptions> options) : IFileService
{
    private static readonly byte[] PdfSignature = [0x25, 0x50, 0x44, 0x46];

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

    private static readonly byte[] PngSignature =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly FileStorageOptions _options = options.Value;

    public async Task<FileUploadResponse> UploadAsync(
        Guid ownerUserId,
        FileUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();

        if (!Enum.IsDefined(request.Purpose))
        {
            errors.Add("purpose", "Purpose is invalid.");
        }

        var safeName = Path.GetFileName(request.FileName ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(safeName))
        {
            errors.Add("file", "A file name is required.");
        }
        else if (safeName.Length > 260)
        {
            errors.Add("file", "The file name must not exceed 260 characters.");
        }

        if (request.Length <= 0)
        {
            errors.Add("file", "The file is empty.");
        }
        else if (request.Length > _options.MaxFileSizeBytes)
        {
            errors.Add(
                "file",
                $"The file must not exceed {FormatMegabytes(_options.MaxFileSizeBytes)} MB.");
        }

        errors.ThrowIfAny();

        await using var buffer = new MemoryStream();

        await request.Content.CopyToAsync(buffer, cancellationToken);

        if (buffer.Length == 0)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["file"] = ["The file is empty."]
                });
        }

        if (buffer.Length > _options.MaxFileSizeBytes)
        {
            throw BusinessException.Validation(
                new Dictionary<string, string[]>
                {
                    ["file"] =
                    [
                        $"The file must not exceed {FormatMegabytes(_options.MaxFileSizeBytes)} MB."
                    ]
                });
        }

        var content = buffer.ToArray();
        var contentType = DetectContentType(content);
        var extension = Path.GetExtension(safeName).ToLowerInvariant();

        var extensionErrors = new ValidationCollector();

        if (contentType is null)
        {
            extensionErrors.Add(
                "file",
                "Only PDF, JPG, and PNG files are allowed.");
        }
        else if (!ExtensionMatches(extension, contentType))
        {
            extensionErrors.Add(
                "file",
                "The file extension does not match its content.");
        }

        extensionErrors.ThrowIfAny();

        var now = clock.UtcNow;
        var storageKey =
            $"files/{request.Purpose.ToString().ToLowerInvariant()}/"
            + $"{now:yyyy}/{now:MM}/{Guid.NewGuid():N}{extension}";

        buffer.Position = 0;
        await storage.SaveAsync(storageKey, buffer, cancellationToken);

        var record = new FileRecord
        {
            OwnerUserId = ownerUserId,
            Purpose = request.Purpose,
            FileName = safeName,
            ContentType = contentType!,
            SizeBytes = content.LongLength,
            StorageKey = storageKey,
            CreatedAt = now
        };

        try
        {
            db.Files.Add(record);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(storageKey, cancellationToken);
            throw;
        }

        return new FileUploadResponse
        {
            Id = record.Id,
            Purpose = record.Purpose,
            FileName = record.FileName,
            ContentType = record.ContentType,
            SizeBytes = record.SizeBytes,
            CreatedAt = record.CreatedAt
        };
    }

    public async Task<FileDownloadResult> DownloadAsync(
        Guid fileId,
        Guid requesterUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var record = await db.Files
            .AsNoTracking()
            .SingleOrDefaultAsync(f => f.Id == fileId, cancellationToken)
            ?? throw BusinessException.NotFound(
                "FILE_NOT_FOUND",
                "The file was not found.");

        if (!isAdmin && record.OwnerUserId != requesterUserId)
        {
            var canAccessAsBookedNurse = record.Purpose
                    == FilePurpose.MedicalDocument
                && await db.PatientDocuments.AnyAsync(
                    d => d.FileId == record.Id
                        && db.Bookings.Any(b =>
                            b.PatientProfileId == d.PatientProfileId
                            && b.NurseProfile.UserId == requesterUserId),
                    cancellationToken);

            var canAccessAsChatParty = record.Purpose
                    == FilePurpose.ChatAttachment
                && await db.ChatMessages.AnyAsync(
                    m => m.FileId == record.Id
                        && db.Bookings.Any(b =>
                            b.Id == m.BookingId
                            && (b.ClientUserId == requesterUserId
                                || b.NurseProfile.UserId == requesterUserId)),
                    cancellationToken);

            if (!canAccessAsBookedNurse && !canAccessAsChatParty)
            {
                throw BusinessException.Forbidden(
                    "FILE_FORBIDDEN",
                    "You are not allowed to access this file.");
            }
        }

        Stream stream;

        try
        {
            stream = await storage.OpenReadAsync(
                record.StorageKey,
                cancellationToken);
        }
        catch (FileNotFoundException)
        {
            throw BusinessException.NotFound(
                "FILE_NOT_FOUND",
                "The file was not found.");
        }

        return new FileDownloadResult
        {
            Content = stream,
            FileName = record.FileName,
            ContentType = record.ContentType
        };
    }

    private static string FormatMegabytes(long bytes)
        => (bytes / (1024d * 1024d)).ToString("0.#");

    private static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= PdfSignature.Length
            && content[..PdfSignature.Length].SequenceEqual(PdfSignature))
        {
            return "application/pdf";
        }

        if (content.Length >= JpegSignature.Length
            && content[..JpegSignature.Length].SequenceEqual(JpegSignature))
        {
            return "image/jpeg";
        }

        if (content.Length >= PngSignature.Length
            && content[..PngSignature.Length].SequenceEqual(PngSignature))
        {
            return "image/png";
        }

        return null;
    }

    private static bool ExtensionMatches(string extension, string contentType)
        => contentType switch
        {
            "application/pdf" => extension == ".pdf",
            "image/jpeg" => extension is ".jpg" or ".jpeg",
            "image/png" => extension == ".png",
            _ => false
        };
}
