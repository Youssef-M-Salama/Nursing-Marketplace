namespace NursingMarketplace.Business.Entities;

public class ChatMessage
{
    public Guid Id { get; set; }

    public Guid BookingId { get; set; }

    public Guid SenderUserId { get; set; }

    public string? Body { get; set; }

    public Guid? FileId { get; set; }

    public DateTime SentAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public Booking Booking { get; set; } = null!;

    public ApplicationUser SenderUser { get; set; } = null!;

    public FileRecord? File { get; set; }
}
