using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Core.Notaries;

public class Notary
{
    public string Id { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Province { get; init; } = string.Empty;
    public IReadOnlyList<string> Languages { get; init; } = Array.Empty<string>();
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? ImageUrl { get; init; }
    public string? BceNumber { get; init; }
    public string? Street { get; init; }
    public string? Number { get; init; }
    public string? Box { get; init; }
    public string? PostalCode { get; init; }
    public string? City { get; init; }
    public bool IsVerified { get; init; }
    public bool IsIdentityVerified { get; init; }
    public bool IsBceValidated { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<AvisAgence> Reviews { get; init; } = [];

    /// <summary>Résumé des avis reçus par le notaire, calculé sur la liste complète.</summary>
    public ResumeAvis GetReviewSummary()
    {
        return new ResumeAvis
        {
            NoteMoyenne = NoteMoyenne.Arrondir(Reviews.Count == 0 ? null : Reviews.Average(a => a.Note)),
            NombreAvis = Reviews.Count,
            Repartition = Enumerable.Range(RepartitionNote.NoteMin, RepartitionNote.NoteMax - RepartitionNote.NoteMin + 1)
                .Reverse()
                .Select(note => new RepartitionNote(note, Reviews.Count(a => a.Note == note)))
                .ToList()
        };
    }
}
