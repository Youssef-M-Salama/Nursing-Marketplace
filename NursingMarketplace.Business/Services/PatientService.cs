using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class PatientService(
    ApplicationDbContext db,
    IClock clock,
    IFieldEncryptor fieldEncryptor) : IPatientService
{
    public async Task<PatientProfileResponse> CreateAsync(
        Guid clientUserId,
        CreatePatientRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new ValidationCollector();
        var fields = ValidateFields(request.FullName, request.Gender, request.BirthDate,
            request.Relation, request.CareNotes, clock.UtcNow, errors);

        if (!request.ConsentGiven)
        {
            errors.Add(
                "consentGiven",
                "Patient consent must be given.");
        }

        errors.ThrowIfAny();

        var now = clock.UtcNow;

        var patient = new PatientProfile
        {
            ClientUserId = clientUserId,
            FullName = fields.FullName,
            Gender = fields.Gender,
            BirthDate = request.BirthDate,
            Relation = request.Relation,
            CareNotes = fieldEncryptor.Encrypt(fields.CareNotes),
            ConsentGiven = true,
            ConsentAt = now,
            IsArchived = false,
            CreatedAt = now
        };

        db.PatientProfiles.Add(patient);
        await db.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(patient.Id, clientUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<PatientProfileResponse>> GetMineAsync(
        Guid clientUserId,
        CancellationToken cancellationToken = default)
    {
        var patients = await Query()
            .AsNoTracking()
            .Where(p => p.ClientUserId == clientUserId && !p.IsArchived)
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        return patients.Select(ToResponse).ToList();
    }

    public async Task<PatientProfileResponse> GetAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var patient = await Query()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                p => p.Id == patientId
                     && p.ClientUserId == clientUserId
                     && !p.IsArchived,
                cancellationToken)
            ?? throw NotFound();

        return ToResponse(patient);
    }

    public async Task<PatientProfileResponse> UpdateAsync(
        Guid clientUserId,
        Guid patientId,
        UpdatePatientRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await LoadOwnedAsync(clientUserId, patientId, cancellationToken);

        var errors = new ValidationCollector();
        var fields = ValidateFields(request.FullName, request.Gender, request.BirthDate,
            request.Relation, request.CareNotes, clock.UtcNow, errors);

        if (Enum.IsDefined(fields.Gender) && fields.Gender != patient.Gender)
        {
            var hasOpenRequest = await db.CareRequests.AnyAsync(
                r => r.PatientProfileId == patient.Id
                     && r.Status == RequestStatus.Open,
                cancellationToken);

            var hasActiveBooking = await db.Bookings.AnyAsync(
                b => b.PatientProfileId == patient.Id
                     && (b.Status == BookingStatus.Confirmed
                         || b.Status == BookingStatus.InProgress),
                cancellationToken);

            if (hasOpenRequest || hasActiveBooking)
            {
                errors.Add(
                    "gender",
                    "Gender cannot be changed while the patient has an open care request or active booking.");
            }
        }

        errors.ThrowIfAny();

        patient.FullName = fields.FullName;
        patient.Gender = fields.Gender;
        patient.BirthDate = request.BirthDate;
        patient.Relation = request.Relation;
        patient.CareNotes = fieldEncryptor.Encrypt(fields.CareNotes);
        patient.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return await BuildResponseAsync(patient.Id, clientUserId, cancellationToken);
    }

    public async Task ArchiveAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var patient = await LoadOwnedAsync(clientUserId, patientId, cancellationToken);

        patient.IsArchived = true;
        patient.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PatientDocumentResponse> AddDocumentAsync(
        Guid clientUserId,
        Guid patientId,
        PatientDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await LoadOwnedAsync(clientUserId, patientId, cancellationToken);

        var errors = new ValidationCollector();
        var title = RequestValidator.OptionalText(
            request.Title,
            errors,
            "title",
            200);

        var file = await db.Files
            .AsNoTracking()
            .SingleOrDefaultAsync(f => f.Id == request.FileId, cancellationToken);

        if (file is null
            || file.OwnerUserId != clientUserId
            || file.Purpose != FilePurpose.MedicalDocument)
        {
            errors.Add(
                "fileId",
                "The file was not found or is not a medical document.");
        }

        errors.ThrowIfAny();

        var resolvedFile = file!;
        var now = clock.UtcNow;

        var document = new PatientDocument
        {
            PatientProfileId = patient.Id,
            FileId = resolvedFile.Id,
            Title = title,
            CreatedAt = now
        };

        db.PatientDocuments.Add(document);
        patient.UpdatedAt = now;

        await db.SaveChangesAsync(cancellationToken);

        return new PatientDocumentResponse
        {
            Id = document.Id,
            PatientProfileId = document.PatientProfileId,
            FileId = document.FileId,
            FileName = resolvedFile.FileName,
            ContentType = resolvedFile.ContentType,
            Title = document.Title,
            CreatedAt = document.CreatedAt
        };
    }

    public async Task<IReadOnlyList<PatientDocumentResponse>> GetDocumentsAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var patient = await LoadOwnedAsync(clientUserId, patientId, cancellationToken);

        return patient.Documents
            .OrderByDescending(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Select(ToDocumentResponse)
            .ToList();
    }

    public async Task DeleteDocumentAsync(
        Guid clientUserId,
        Guid patientId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var patient = await LoadOwnedAsync(clientUserId, patientId, cancellationToken);

        var document = patient.Documents
            .SingleOrDefault(d => d.Id == documentId)
            ?? throw BusinessException.NotFound(
                "PATIENT_DOCUMENT_NOT_FOUND",
                "The patient document was not found.");

        db.PatientDocuments.Remove(document);
        patient.UpdatedAt = clock.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }

    private static (string FullName, Gender Gender, string? CareNotes) ValidateFields(
        string? fullName,
        Gender? gender,
        DateOnly? birthDate,
        PatientRelation relation,
        string? careNotes,
        DateTime now,
        ValidationCollector errors)
    {
        var validatedName = RequestValidator.RequiredName(
            fullName,
            errors,
            "fullName",
            150);

        if (gender is null || !Enum.IsDefined(gender.Value))
        {
            errors.Add("gender", "Gender is required.");
        }

        if (!Enum.IsDefined(relation))
        {
            errors.Add("relation", "Relation is invalid.");
        }

        if (birthDate is { } value && value > DateOnly.FromDateTime(now))
        {
            errors.Add("birthDate", "Birth date cannot be in the future.");
        }

        var validatedNotes = RequestValidator.OptionalText(
            careNotes,
            errors,
            "careNotes",
            2000);

        return (
            validatedName,
            gender ?? default,
            validatedNotes);
    }

    private async Task<PatientProfile> LoadOwnedAsync(
        Guid clientUserId,
        Guid patientId,
        CancellationToken cancellationToken)
        => await Query()
            .SingleOrDefaultAsync(
                p => p.Id == patientId
                     && p.ClientUserId == clientUserId
                     && !p.IsArchived,
                cancellationToken)
            ?? throw NotFound();

    private IQueryable<PatientProfile> Query()
        => db.PatientProfiles
            .Include(p => p.Documents)
            .ThenInclude(d => d.File);

    private async Task<PatientProfileResponse> BuildResponseAsync(
        Guid patientId,
        Guid clientUserId,
        CancellationToken cancellationToken)
    {
        var patient = await Query()
            .AsNoTracking()
            .SingleAsync(
                p => p.Id == patientId && p.ClientUserId == clientUserId,
                cancellationToken);

        return ToResponse(patient);
    }

    private PatientProfileResponse ToResponse(PatientProfile patient)
        => new()
        {
            Id = patient.Id,
            ClientUserId = patient.ClientUserId,
            FullName = patient.FullName,
            Gender = patient.Gender,
            BirthDate = patient.BirthDate,
            Relation = patient.Relation,
            CareNotes = fieldEncryptor.Decrypt(patient.CareNotes),
            ConsentGiven = patient.ConsentGiven,
            ConsentAt = patient.ConsentAt,
            IsArchived = patient.IsArchived,
            CreatedAt = patient.CreatedAt,
            UpdatedAt = patient.UpdatedAt,
            Documents = patient.Documents
                .OrderByDescending(d => d.CreatedAt)
                .ThenBy(d => d.Id)
                .Select(ToDocumentResponse)
                .ToList()
        };

    private static PatientDocumentResponse ToDocumentResponse(PatientDocument document)
        => new()
        {
            Id = document.Id,
            PatientProfileId = document.PatientProfileId,
            FileId = document.FileId,
            FileName = document.File.FileName,
            ContentType = document.File.ContentType,
            Title = document.Title,
            CreatedAt = document.CreatedAt
        };

    private static BusinessException NotFound()
        => BusinessException.NotFound(
            "PATIENT_PROFILE_NOT_FOUND",
            "The patient profile was not found.");
}
