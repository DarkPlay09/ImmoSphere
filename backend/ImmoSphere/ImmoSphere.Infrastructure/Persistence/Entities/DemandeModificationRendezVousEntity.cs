using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Infrastructure.Persistence.Entities;

public class DemandeModificationRendezVousEntity
{
    public int Id { get; set; }

    public int RendezVousId { get; set; }
    public RendezVousEntity RendezVous { get; set; } = null!;

    public int InitiateurId { get; set; }
    public UtilisateurEntity Initiateur { get; set; } = null!;

    public int DestinataireId { get; set; }
    public UtilisateurEntity Destinataire { get; set; } = null!;

    public int AncienneDisponibiliteId { get; set; }
    public DisponibiliteEntity AncienneDisponibilite { get; set; } = null!;

    public int NouvelleDisponibiliteId { get; set; }
    public DisponibiliteEntity NouvelleDisponibilite { get; set; } = null!;

    public DateTime AncienneDateHeureUtc { get; set; }
    public int AncienneDureeMinutes { get; set; }

    public DateTime NouvelleDateHeureUtc { get; set; }
    public int NouvelleDureeMinutes { get; set; }

    public DateTime CreeLeUtc { get; set; }
    public DateTime ExpireLeUtc { get; set; }
    public DateTime? TraiteeLeUtc { get; set; }

    public StatutDemandeModificationRendezVous Statut { get; set; }
        = StatutDemandeModificationRendezVous.EnAttente;
}