using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Common;

public static class NurseStatusMachine
{
    public static void EnsureCanSubmit(NurseStatus status)
        => EnsureTransition(
            status,
            "submit the profile",
            NurseStatus.Draft,
            NurseStatus.Rejected);

    public static void EnsureCanStartReview(NurseStatus status)
        => EnsureTransition(
            status,
            "start the review",
            NurseStatus.Pending);

    public static void EnsureCanApprove(NurseStatus status)
        => EnsureTransition(
            status,
            "approve the profile",
            NurseStatus.UnderReview);

    public static void EnsureCanReject(NurseStatus status)
        => EnsureTransition(
            status,
            "reject the profile",
            NurseStatus.UnderReview);

    public static void EnsureCanSuspend(NurseStatus status)
        => EnsureTransition(
            status,
            "suspend the profile",
            NurseStatus.Approved);

    public static void EnsureCanUnsuspend(NurseStatus status)
        => EnsureTransition(
            status,
            "unsuspend the profile",
            NurseStatus.Suspended);

    private static void EnsureTransition(
        NurseStatus status,
        string action,
        params NurseStatus[] allowedFrom)
    {
        if (allowedFrom.Contains(status))
        {
            return;
        }

        throw BusinessException.Conflict(
            "NURSE_INVALID_STATUS",
            $"A nurse profile with status '{status}' cannot {action}.");
    }
}
