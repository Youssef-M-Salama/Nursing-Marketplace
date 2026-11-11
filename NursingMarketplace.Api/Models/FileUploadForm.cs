using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Api.Models;

public sealed class FileUploadForm
{
    public IFormFile? File { get; set; }

    public FilePurpose Purpose { get; set; }
}
