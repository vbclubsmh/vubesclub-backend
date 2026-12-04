namespace VubesClub.Api.Persistence;

/// <summary>Onay sonrası üyenin geldiği adımlar. Yalnız zaman damgaları tutulur; Id üyenin kimliğidir.</summary>
public sealed class MemberJourney
{
    public Guid Id { get; set; }

    public DateTime? ApprovedAt { get; set; }
    public string? WelcomeStatus { get; set; }
    public DateTime? WelcomeAt { get; set; }
    public DateTime? CodeRequestedAt { get; set; }
    public DateTime? SignedInAt { get; set; }
    public DateTime? SeenAt { get; set; }
    public DateTime? EventsSeenAt { get; set; }
}
