namespace ImmoSphere.Domain.Core.Bien;

public enum StatutCreationRendezVous
{
    Cree,
    BienIntrouvable,
    BienIndisponible,
    CreneauIntrouvable,
    CreneauIndisponible,
    DemandeurIntrouvable,
    AnnonceurIndisponible,
    PropreBien
}

public sealed record ResultatCreationRendezVous(
    StatutCreationRendezVous Statut,
    int? RendezVousId = null);