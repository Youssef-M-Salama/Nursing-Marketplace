using NursingMarketplace.Business.Dtos.Booking;
using NursingMarketplace.Business.Dtos.Common;
using NursingMarketplace.Business.Dtos.Patient;
using NursingMarketplace.Business.Enums;

namespace NursingMarketplace.Business.Services.Abstractions;

public interface IBookingService
{
    Task<PagedResponse<BookingSummaryResponse>> GetMineAsync(
        Guid userId,
        string role,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<BookingResponse> GetAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<BookingResponse> StartAsync(
        Guid nurseUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<BookingResponse> ConfirmCompletionAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<BookingResponse> CancelAsync(
        Guid userId,
        string role,
        Guid bookingId,
        CancelBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientDocumentResponse>> GetPatientDocumentsAsync(
        Guid nurseUserId,
        Guid bookingId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<FlaggedBookingResponse>> GetFlaggedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> AutoConfirmDueAsync(
        CancellationToken cancellationToken = default);

    Task FlagForNurseAsync(
        Guid nurseProfileId,
        DateTime now,
        CancellationToken cancellationToken = default);
}
