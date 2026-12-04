namespace VubesClub.Api.Persistence;

/// <summary>Studio'dan gönderilen etkinlik hatırlatma e-postalarının kaydı.</summary>
public sealed class ReminderLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BookingId { get; set; }
    public required string Status { get; set; }
    public DateTime SentAt { get; set; }
}
