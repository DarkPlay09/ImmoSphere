namespace ImmoSphere.Domain.Core.Financement;

/// <summary>
/// Taux débiteur annuel effectif publié pour une formule
/// de crédit hypothécaire à taux fixe.
/// </summary>
public sealed record TauxHypothecaireBancaire(
    string CodeBanque,
    string NomBanque,
    decimal TauxAnnuelPourcent,
    int DureeMinMois,
    int DureeMaxMois,
    decimal? QuotiteMaxPourcent,
    string? Conditions,
    DateOnly DateReleve,
    string Source,
    Uri UrlSource,
    DateTimeOffset RecupereLe
);