using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>Suspension (temporaire ou définitive) appliquée par un administrateur (UC 32).</summary>
public class SuspensionUtilisateurEntity
{
    public int Id { get; set; }
    public int UtilisateurId { get; set; }
    public UtilisateurEntity Utilisateur { get; set; } = null!;
    public string Type { get; set; } = ReglesModerationAdmin.TypeSuspensionTemporaire;
    public string Motif { get; set; } = string.Empty;
    public DateTime DateDebutUtc { get; set; }
    public DateTime? DateFinUtc { get; set; }
    public DateTime? DateLeveeUtc { get; set; }
    public int? AdminId { get; set; }
    public UtilisateurEntity? Admin { get; set; }
    public int? AdminLeveeId { get; set; }
    public UtilisateurEntity? AdminLevee { get; set; }
}

/// <summary>Avertissement formel envoyé à un utilisateur par un administrateur (UC 32, US 32.3).</summary>
public class AvertissementUtilisateurEntity
{
    public int Id { get; set; }
    public int UtilisateurId { get; set; }
    public UtilisateurEntity Utilisateur { get; set; } = null!;
    public int? AdminId { get; set; }
    public UtilisateurEntity? Admin { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime DateEnvoiUtc { get; set; }
}

/// <summary>Signalement d'un compte utilisateur en attente de modération (UC 32).</summary>
public class SignalementUtilisateurEntity
{
    public int Id { get; set; }
    public int UtilisateurSignaleId { get; set; }
    public UtilisateurEntity UtilisateurSignale { get; set; } = null!;
    public int? AuteurId { get; set; }
    public UtilisateurEntity? Auteur { get; set; }
    public string Motif { get; set; } = string.Empty;
    public string? Commentaire { get; set; }
    public DateTime DateSignalement { get; set; }
    public string Statut { get; set; } = ReglesModerationAdmin.StatutSignalementEnAttente;
}

/// <summary>Signalement d'une annonce immobilière en attente de modération (UC 33).</summary>
public class SignalementBienEntity
{
    public int Id { get; set; }
    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;
    public int? AuteurId { get; set; }
    public UtilisateurEntity? Auteur { get; set; }
    public string Motif { get; set; } = string.Empty;
    public string? Commentaire { get; set; }
    public DateTime DateSignalement { get; set; }
    public string Statut { get; set; } = ReglesModerationAdmin.StatutSignalementEnAttente;
    public string? MotifDecision { get; set; }
    public DateTime? DateTraitementUtc { get; set; }
    public int? AdminId { get; set; }
    public UtilisateurEntity? Admin { get; set; }
}

/// <summary>
/// Archive d'un avis supprimé par la modération (UC 34) : assure l'unicité de décision (concurrence 409)
/// et alimente l'onglet « Supprimés » après suppression réelle de l'avis de la table <c>avis</c>.
/// </summary>
public class DecisionModerationAvisEntity
{
    public int Id { get; set; }
    public int AvisId { get; set; }
    public string AuteurPrenom { get; set; } = string.Empty;
    public string AuteurNom { get; set; } = string.Empty;
    public string AuteurRole { get; set; } = string.Empty;
    public bool EstAcheteurVerifie { get; set; }
    public string ProfilEvalueNom { get; set; } = string.Empty;
    public string ProfilEvalueType { get; set; } = string.Empty;
    public int Note { get; set; }
    public string? Commentaire { get; set; }
    public DateTime DatePublicationUtc { get; set; }
    public string MotifPrincipal { get; set; } = string.Empty;
    public int NombreSignalements { get; set; }
    public DateTime DernierSignalementUtc { get; set; }
    public string MotifDecision { get; set; } = string.Empty;
    public DateTime DateTraitementUtc { get; set; }
    public int? AdminId { get; set; }
    public UtilisateurEntity? Admin { get; set; }
}
