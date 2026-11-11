using NursingMarketplace.Business.Dtos.Files;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IFileService
{
    Task<FileUploadResponse> UploadAsync(
        Guid ownerUserId,
        FileUploadRequest request,
        CancellationToken cancellationToken = default);

    Task<FileDownloadResult> DownloadAsync(
        Guid fileId,
        Guid requesterUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
