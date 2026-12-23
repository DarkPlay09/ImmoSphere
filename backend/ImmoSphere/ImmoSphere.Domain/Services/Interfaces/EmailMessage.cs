namespace ImmoSphere.Domain.Services.Interfaces;

public enum EmailType
{
    Registration,
    PasswordReset,
    EmailChange,
    AgencyRequest,
    AdminGranted,
    AdminRemoved,
    AgencyJoined,
    AgencyLeft,
    AgencyManager,
    AgencyApproved,
    AgencyRejected,
    NotaryApproved,
    NotaryRejected,
    Warning,
    TemporarySuspension,
    PermanentSuspension,
    AccountRestored,
    ListingRemoved,
    ReviewRemoved,
    VisitProposed,
    VisitAccepted,
    VisitDeclined,
    VisitExpired,
    VisitCancelled,
    PropertySold,
    PropertyRented,
    SlotReleased
}

// Le domaine fournit des données brutes. L'adaptateur e-mail les traduit et les encode.
public record EmailMessage(EmailType Type)
{
    public string? Language { get; init; }
    public string? AccountId { get; init; }
    public int? Reference { get; init; }
    public string? Code { get; init; }
    public string? FirstName { get; init; }
    public string? Name { get; init; }
    public string? Reason { get; init; }
    public DateTime? UntilUtc { get; init; }
    public VisitDetails? Visit { get; init; }
}

public record VisitDetails(int Id, string? Title)
{
    public DateTime? StartUtc { get; init; }
    public DateTime? ProposedUtc { get; init; }
    public DateTime? ExpiresUtc { get; init; }
    public int? Duration { get; init; }
    public int? ProposedDuration { get; init; }
    public bool ProposalCancelled { get; init; }
}
