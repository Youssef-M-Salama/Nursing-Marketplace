namespace NursingMarketplace.Business.Services;

public sealed record NotificationTemplate(
    string TitleAr,
    string TitleEn,
    string BodyAr,
    string BodyEn);

public static class NotificationTemplates
{
    private static readonly Dictionary<string, NotificationTemplate> Templates =
        new(StringComparer.Ordinal)
        {
            [NotificationTypes.NurseReviewStarted] = new(
                "ملف التمريض قيد المراجعة",
                "Nurse profile under review",
                "ملفك قيد المراجعة الآن.",
                "Your profile is now under review."),
            [NotificationTypes.NurseApproved] = new(
                "تمت الموافقة على ملف التمريض",
                "Nurse profile approved",
                "تمت الموافقة على ملفك.",
                "Your nurse profile has been approved."),
            [NotificationTypes.NurseRejected] = new(
                "تم رفض ملف التمريض",
                "Nurse profile rejected",
                "تم رفض ملفك. يرجى مراجعة التفاصيل.",
                "Your nurse profile was rejected."),
            [NotificationTypes.NurseSuspended] = new(
                "تم إيقاف ملف التمريض",
                "Nurse profile suspended",
                "تم إيقاف ملفك مؤقتاً.",
                "Your nurse profile was suspended."),
            [NotificationTypes.NurseUnsuspended] = new(
                "تمت إعادة تفعيل ملف التمريض",
                "Nurse profile reinstated",
                "تمت إعادة تفعيل ملفك.",
                "Your nurse profile has been reinstated."),
            [NotificationTypes.NewRequest] = new(
                "طلب رعاية جديد",
                "New care request",
                "يوجد طلب رعاية جديد يطابق تخصصك ومنطقتك.",
                "A new care request matches your specialty and area."),
            [NotificationTypes.OfferReceived] = new(
                "عرض جديد",
                "New offer",
                "لقد استلمت عرضاً جديداً على طلب الرعاية الخاص بك.",
                "You have received a new offer on your care request."),
            [NotificationTypes.OfferAccepted] = new(
                "تم قبول عرضك",
                "Offer accepted",
                "تم قبول عرضك وتم إنشاء حجز.",
                "Your offer has been accepted."),
            [NotificationTypes.OfferClosed] = new(
                "تم إغلاق عرضك",
                "Offer closed",
                "تم حجز طلب الرعاية مع ممرض آخر.",
                "The care request has been booked with another nurse."),
            [NotificationTypes.BookingStarted] = new(
                "بدأ الحجز",
                "Booking started",
                "قام الممرض/الممرضة بوضع علامة بدء الحجز.",
                "The nurse has marked your booking as started."),
            [NotificationTypes.BookingCompleted] = new(
                "اكتمل الحجز",
                "Booking completed",
                "تم إكمال الحجز.",
                "The booking has been completed."),
            [NotificationTypes.BookingCancelled] = new(
                "تم إلغاء الحجز",
                "Booking cancelled",
                "تم إلغاء الحجز.",
                "The booking has been cancelled."),
            [NotificationTypes.NewChatMessage] = new(
                "رسالة جديدة",
                "New message",
                "لديك رسالة جديدة في المحادثة.",
                "You have a new chat message.")
        };

    public static NotificationTemplate Resolve(
        string type,
        string fallbackTitle,
        string fallbackBody)
        => Templates.TryGetValue(type, out var template)
            ? template
            : new NotificationTemplate(
                fallbackTitle,
                fallbackTitle,
                fallbackBody,
                fallbackBody);
}
