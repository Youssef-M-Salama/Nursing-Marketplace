using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Admin;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Tests;

public sealed class AdminReferenceServiceTests
{
    [Fact]
    public async Task CreateSpecialty_PersistsAndRejectsDuplicateEnglishName()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();

        var created = await admin.CreateSpecialtyAsync(
            new SpecialtyRequest
            {
                NameAr = "تمريض تجريبي",
                NameEn = "Test Nursing",
                Description = "Temporary specialty."
            },
            actorId,
            null);

        Assert.True(created.Id > 0);
        Assert.True(created.IsActive);
        Assert.Equal("Test Nursing", created.NameEn);

        var duplicate = await Assert.ThrowsAsync<BusinessException>(
            () => admin.CreateSpecialtyAsync(
                new SpecialtyRequest
                {
                    NameAr = "اسم آخر",
                    NameEn = "test nursing"
                },
                actorId,
                null));

        Assert.Equal("SPECIALTY_EXISTS", duplicate.Code);
        Assert.Equal(409, duplicate.StatusCode);
    }

    [Fact]
    public async Task UpdateSpecialty_ChangesFieldsAndAllowsKeepingName()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();

        var created = await admin.CreateSpecialtyAsync(
            new SpecialtyRequest
            {
                NameAr = "تمريض تجريبي",
                NameEn = "Test Nursing"
            },
            actorId,
            null);

        var updated = await admin.UpdateSpecialtyAsync(
            created.Id,
            new SpecialtyRequest
            {
                NameAr = "تمريض تجريبي محدث",
                NameEn = "Test Nursing",
                Description = "Updated description."
            },
            actorId,
            null);

        Assert.Equal("تمريض تجريبي محدث", updated.NameAr);
        Assert.Equal("Updated description.", updated.Description);

        var duplicate = await Assert.ThrowsAsync<BusinessException>(
            () => admin.UpdateSpecialtyAsync(
                created.Id,
                new SpecialtyRequest
                {
                    NameAr = "مكرر",
                    NameEn = "Geriatric Nursing"
                },
                actorId,
                null));

        Assert.Equal("SPECIALTY_EXISTS", duplicate.Code);
    }

    [Fact]
    public async Task CreateSpecialty_ValidatesRequiredFields()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();

        var exception = await Assert.ThrowsAsync<BusinessException>(
            () => admin.CreateSpecialtyAsync(
                new SpecialtyRequest
                {
                    NameAr = " ",
                    NameEn = "",
                    Description = new string('x', 501)
                },
                actorId,
                null));

        Assert.Equal("VALIDATION_ERROR", exception.Code);
        Assert.NotNull(exception.Errors);
        Assert.Equal(
            new[] { "nameAr", "nameEn", "description" }.OrderBy(key => key),
            exception.Errors.Keys.OrderBy(key => key));
    }

    [Fact]
    public async Task CreateService_RequiresKnownSpecialties()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();

        var missing = await Assert.ThrowsAsync<BusinessException>(
            () => admin.CreateServiceAsync(
                new ServiceRequest
                {
                    NameAr = "خدمة",
                    NameEn = "Service Without Specialty",
                    SpecialtyIds = []
                },
                actorId,
                null));

        Assert.Equal("VALIDATION_ERROR", missing.Code);
        Assert.Contains("specialtyIds", missing.Errors!.Keys);

        var unknown = await Assert.ThrowsAsync<BusinessException>(
            () => admin.CreateServiceAsync(
                new ServiceRequest
                {
                    NameAr = "خدمة",
                    NameEn = "Service With Unknown Specialty",
                    SpecialtyIds = [999999]
                },
                actorId,
                null));

        Assert.Equal("VALIDATION_ERROR", unknown.Code);
        Assert.Contains("specialtyIds", unknown.Errors!.Keys);
    }

    [Fact]
    public async Task UpdateService_ReplacesSpecialtyLinks()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var specialties = (await admin.GetSpecialtiesAsync())
            .Take(2)
            .ToList();

        var created = await admin.CreateServiceAsync(
            new ServiceRequest
            {
                NameAr = "خدمة تجريبية",
                NameEn = "Test Service",
                SpecialtyIds = [specialties[0].Id]
            },
            actorId,
            null);

        var updated = await admin.UpdateServiceAsync(
            created.Id,
            new ServiceRequest
            {
                NameAr = "خدمة محدثة",
                NameEn = "Test Service Updated",
                SpecialtyIds = [specialties[1].Id]
            },
            actorId,
            null);

        Assert.Equal("Test Service Updated", updated.NameEn);
        Assert.Equal([specialties[1].Id], updated.SpecialtyIds);

        var storedLinks = await db.ServiceSpecialties
            .Where(ss => ss.ServiceId == created.Id)
            .Select(ss => ss.SpecialtyId)
            .ToListAsync();

        Assert.Equal([specialties[1].Id], storedLinks);
    }

    [Fact]
    public async Task SetActive_WritesAuditLog()
    {
        await using var host = await TestHost.CreateAsync();
        using var scope = host.CreateScope();
        var admin = scope.ServiceProvider.GetRequiredService<IAdminReferenceService>();
        var actorId = await host.RegisterClientAsync();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var specialty = (await admin.GetSpecialtiesAsync())[0];

        var result = await admin.SetSpecialtyActiveAsync(
            specialty.Id,
            false,
            actorId,
            "127.0.0.1");

        Assert.False(result.IsActive);

        var audit = await db.AuditLogs.SingleAsync(
            a => a.Action == "Admin.SpecialtyStatusChanged"
                && a.ActorUserId == actorId);

        Assert.NotNull(audit.Details);
        Assert.Contains($"\"Id\":{specialty.Id}", audit.Details);
    }
}
