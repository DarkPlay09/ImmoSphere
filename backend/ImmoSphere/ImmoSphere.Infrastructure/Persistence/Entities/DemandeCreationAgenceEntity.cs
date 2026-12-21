namespace ImmoSphere.Infrastructure.Persistence.Entities;

// Propriétés tirées du MCD V3 ; types et nullabilités à valider avec le MLD/SQL.
public class DemandeCreationAgenceEntity
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Colonnes additives nécessaires à l'examen des demandes par l'administrateur (UC 39).
    public DateTime? DateDemandeUtc { get; set; }
    public string? Localite { get; set; }
    public string? CodePostal { get; set; }
    public string? NumeroBce { get; set; }

    public string? Rue { get; set; }
    public string? Numero { get; set; }
    public string? Telephone { get; set; }
    public string? Email { get; set; }
    public DateTime? ConditionsAccepteesUtc { get; set; }

    // Relations EF Core (choix à vérifier contre le MLD Looping)
    public int? UtilisateurId { get; set; }
    public UtilisateurEntity? Utilisateur { get; set; }
}
