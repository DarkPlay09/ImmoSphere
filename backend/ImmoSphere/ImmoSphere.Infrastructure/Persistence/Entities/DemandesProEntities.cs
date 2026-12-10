namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>
/// Décision d'un administrateur sur une demande professionnelle (UC 39). L'index unique (type, référence)
/// garantit qu'une demande n'est décidée qu'une fois. Les informations affichées sont copiées pour garder
/// l'historique lisible même si la demande d'origine change (le GUID d'une vérification notaire est effacé).
/// </summary>
public class DecisionDemandeProEntity
{
    public int Id { get; set; }
    public string TypeDemande { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public int? DemandeurId { get; set; }
    public UtilisateurEntity? Demandeur { get; set; }
    public string EntiteNom { get; set; } = string.Empty;
    public string? Localite { get; set; }
    public string? CodePostal { get; set; }
    public DateTime? DateDemandeUtc { get; set; }
    public string Statut { get; set; } = string.Empty;
    public string? Motif { get; set; }
    public DateTime DateDecisionUtc { get; set; }
    public int? AdminId { get; set; }
    public UtilisateurEntity? Admin { get; set; }
}

/// <summary>
/// Pièce justificative d'une demande professionnelle. Le contenu est stocké en base et n'est jamais
/// servi publiquement : seul un administrateur peut l'ouvrir via l'API d'administration.
/// </summary>
public class JustificatifDemandeProEntity
{
    public int Id { get; set; }
    public string TypeDemande { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string NomFichier { get; set; } = string.Empty;
    public string TypeContenu { get; set; } = string.Empty;
    public long Taille { get; set; }
    public byte[] Contenu { get; set; } = [];
    public DateTime DateDepotUtc { get; set; }
}
