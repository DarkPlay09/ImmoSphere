namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed record DemandeModificationRendezVousResponseDto(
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
    DateTime CreeLeUtc,
    DateTime ExpireLeUtc,
    string Statut,
    DateTime? TraiteeLeUtc);