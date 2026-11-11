using System.Text;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Files;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class FileServiceTests
{
    [Fact]
    public async Task Owner_CanDownloadUploadedFile()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync();
        var fileId = await NurseTestHelpers.UploadFileAsync(host, ownerId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFileService>();

        await using var download = await service.DownloadAsync(
            fileId,
            ownerId,
            isAdmin: false);

        Assert.Equal("document.png", download.FileName);
        Assert.Equal("image/png", download.ContentType);
        Assert.True(download.Content.Length > 0);
    }

    [Fact]
    public async Task NonOwner_CannotDownloadFile()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync("01000000011");
        var otherId = await host.RegisterClientAsync("01000000022");
        var fileId = await NurseTestHelpers.UploadFileAsync(host, ownerId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFileService>();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.DownloadAsync(fileId, otherId, isAdmin: false));

        Assert.Equal("FILE_FORBIDDEN", exception.Code);
        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public async Task Admin_CanDownloadAnyFile()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync("01000000011");
        var adminId = await host.RegisterClientAsync("01000000033");
        var fileId = await NurseTestHelpers.UploadFileAsync(host, ownerId);

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFileService>();

        await using var download = await service.DownloadAsync(
            fileId,
            adminId,
            isAdmin: true);

        Assert.Equal("image/png", download.ContentType);
    }

    [Fact]
    public async Task Upload_RejectsUnsupportedContent()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync();

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFileService>();

        var bytes = Encoding.UTF8.GetBytes("not a supported file");

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.UploadAsync(
                ownerId,
                new FileUploadRequest
                {
                    Content = new MemoryStream(bytes),
                    FileName = "notes.txt",
                    ContentType = "text/plain",
                    Length = bytes.Length,
                    Purpose = FilePurpose.NurseDocument
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("file", exception.Errors!.Keys);
    }

    [Fact]
    public async Task Upload_RejectsExtensionContentMismatch()
    {
        await using var host = await TestHost.CreateAsync();
        var ownerId = await host.RegisterClientAsync();

        using var scope = host.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFileService>();

        var bytes = new byte[]
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00
        };

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => service.UploadAsync(
                ownerId,
                new FileUploadRequest
                {
                    Content = new MemoryStream(bytes),
                    FileName = "document.pdf",
                    ContentType = "application/pdf",
                    Length = bytes.Length,
                    Purpose = FilePurpose.NurseDocument
                }));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.Contains("file", exception.Errors!.Keys);
    }
}
