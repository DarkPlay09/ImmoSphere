namespace ImmoSphere.Domain.Core.Financement;

public sealed record ResultatTauxHypothecaireReference(
    TauxHypothecaireReference Taux,
    bool ActualisationIndisponible
);