using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IEligibilityService
{
    IQueryable<CareRequest> EligibleRequestsFor(NurseProfile nurse);

    void EnsureNurseCanServe(NurseProfile nurse, CareRequest request);
}
