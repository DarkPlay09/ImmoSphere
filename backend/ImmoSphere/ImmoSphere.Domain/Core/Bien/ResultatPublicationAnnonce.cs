namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatPublicationAnnonce(
    StatutPublicationAnnonce Statut,
    IReadOnlyList<string>? ChampsManquants = null
);
