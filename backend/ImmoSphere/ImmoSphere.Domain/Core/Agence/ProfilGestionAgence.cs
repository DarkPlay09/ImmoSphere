namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Champs du profil d'une agence modifiables par son agent gestionnaire (UC26, US 26.1).
/// Ne contient ni le numéro BCE, ni le numéro IPI, ni le logo : ils ne passent jamais par la modification du profil.
/// Les listes fermées contiennent des codes stables (voir <see cref="ReferentielGestionAgence"/>).
/// </summary>
public class ModificationProfilAgence
{
    public string Nom { get; set; } = string.Empty;
    public string? FormeJuridique { get; set; }
    public int? AnneeFondation { get; set; }

    public string? RueEtNumero { get; set; }
    public string? CodePostal { get; set; }
    public string? Localite { get; set; }
    public string? Region { get; set; }
    public string? Telephone { get; set; }
    public string? Mail { get; set; }
    public string? SiteWeb { get; set; }
    public string? Horaires { get; set; }

    public string? Description { get; set; }
    public IReadOnlyList<string> Perimetres { get; set; } = [];
    public IReadOnlyList<string> Typologies { get; set; } = [];
    public IReadOnlyList<string> Langues { get; set; } = [];
    public IReadOnlyList<string> Services { get; set; } = [];
}

/// <summary>Profil complet lu par l'agent gestionnaire : champs modifiables, identifiants officiels et logo.</summary>
public class ProfilGestionAgence : ModificationProfilAgence
{
    public int Id { get; set; }

    /// <summary>Numéro d'entreprise (BCE), en lecture seule.</summary>
    public string? Bce { get; set; }

    /// <summary>Numéro d'agrément IPI, en lecture seule.</summary>
    public string? NumeroIpi { get; set; }

    /// <summary>Chemin du logo servi par l'API ; <c>null</c> sans logo.</summary>
    public string? Logo { get; set; }
}

/// <summary>Utilisateur connecté vu par l'espace de gestion : gestionnaire, agent d'agence, agence et identifiant applicatif.</summary>
public record GestionnaireAgence(bool EstGestionnaire, int? AgenceId, bool EstAgent = false, int? UtilisateurId = null);
