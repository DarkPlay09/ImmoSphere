namespace ImmoSphere.Domain.Core.Bien;

public sealed record DemandeModificationRendezVous
(
    int Id,
    int RendezVousId,
    int InitiateurId,
    int DestinataireId,
    int AncienneDisponibiliteId,
    int NouvelleDisponibiliteId,
    DateTime AncienneDateHeureUtc,
    int AncienneDureeMinutes,
    DateTime NouvelleDateHeureUtc,
    int NouvelleDureeMinutes,
    DateTime CreerLeUtc,
    DateTime ExpireLeUtc,
    StatutDemandeModificationRendezVous Statut = StatutDemandeModificationRendezVous.EnAttente,
    DateTime? TraiteeLeUtc = null
);