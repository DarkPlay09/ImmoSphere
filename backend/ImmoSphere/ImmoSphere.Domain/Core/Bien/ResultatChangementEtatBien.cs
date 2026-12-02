namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatChangementEtatBien
(
    StatutChangementEtatBien Statut,
    EtatCommercialBienResume? Bien = null,
    int NombreRendezVousAnnules = 0,
    int NombreDisponibilitesSupprimees = 0);