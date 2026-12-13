namespace ImmoSphere.Domain.Core.Financement;

public sealed record TauxHypothecaireReference(
    decimal TauxAnnuelPourcent,
    DateOnly MoisReference,
    string Source,
    Uri UrlSource,
    DateTimeOffset RecupereLe,
    int FixationInitialeSuperieureAAnnees
);