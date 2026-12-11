using Microsoft.EntityFrameworkCore;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Data;
using NursingMarketplace.Business.Entities;
using NursingMarketplace.Business.Enums;
using NursingMarketplace.Business.Services.Abstractions;

namespace NursingMarketplace.Business.Services;

public sealed class EligibilityService(
    ApplicationDbContext db,
    IClock clock) : IEligibilityService
{
    public IQueryable<CareRequest> EligibleRequestsFor(NurseProfile nurse)
    {
        var now = clock.UtcNow;

        return db.CareRequests
            .AsNoTracking()
            .Where(r => r.Status == RequestStatus.Open
                && r.ExpiresAt > now
                && r.PatientGender == nurse.Gender
                && r.SpecialtyId == nurse.SpecialtyId
                && (r.GovernorateId == nurse.GovernorateId
                    || db.NurseServiceAreas.Any(a =>
                        a.NurseProfileId == nurse.Id
                        && a.CityId == r.CityId))
                && (r.ServiceId == null
                    || db.NurseServices.Any(s =>
                        s.NurseProfileId == nurse.Id
                        && s.ServiceId == r.ServiceId)));
    }

    public void EnsureNurseCanServe(NurseProfile nurse, CareRequest request)
    {
        if (nurse.Status != NurseStatus.Approved)
        {
            throw BusinessException.Forbidden(
                "NURSE_NOT_APPROVED",
                "Only approved nurses can perform this action.");
        }

        if (request.PatientGender != nurse.Gender)
        {
            throw BusinessException.Forbidden(
                "GENDER_MISMATCH",
                "This request does not match the nurse's gender rule.");
        }

        var coversArea = request.GovernorateId == nurse.GovernorateId
            || db.NurseServiceAreas.Any(a =>
                a.NurseProfileId == nurse.Id
                && a.CityId == request.CityId);

        if (!coversArea)
        {
            throw BusinessException.Forbidden(
                "AREA_NOT_COVERED",
                "The nurse does not cover the request area.");
        }

        var qualified = request.SpecialtyId == nurse.SpecialtyId
            && (request.ServiceId is not { } serviceId
                || db.NurseServices.Any(s =>
                    s.NurseProfileId == nurse.Id
                    && s.ServiceId == serviceId));

        if (!qualified)
        {
            throw BusinessException.Forbidden(
                "NOT_QUALIFIED",
                "The nurse is not qualified for this request.");
        }

        var slots = db.NurseAvailability
            .AsNoTracking()
            .Where(a => a.NurseProfileId == nurse.Id)
            .ToList();

        if (!NurseAvailabilityChecker.Covers(slots, request.StartAt, request.EndAt))
        {
            throw BusinessException.Conflict(
                "NOT_AVAILABLE",
                "The nurse is not available for the requested time.");
        }

        if (request.Status != RequestStatus.Open
            || request.ExpiresAt <= clock.UtcNow)
        {
            throw BusinessException.Conflict(
                "REQUEST_CLOSED",
                "The care request is no longer open.");
        }
    }
}
