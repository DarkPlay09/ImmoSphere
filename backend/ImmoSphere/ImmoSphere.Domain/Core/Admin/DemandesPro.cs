namespace ImmoSphere.Domain.Core.Admin;

/// <summary>Constantes de la validation des demandes professionnelles (UC 39).</summary>
public static class ReglesDemandesPro
{
    /// <summary>Nombre de demandes en attente affichées sur le tableau de bord.</summary>
    public const int NombreDemandesRecentes = 3;

    public const string CodeTypeCreationAgence = "agence";
    public const string CodeTypeVerificationNotaire = "notaire";

    public const string StatutAcceptee = "ACCEPTEE";
    public const string StatutRefusee = "REFUSEE";

    public const int LongueurMaxReference = 64;
    public const int LongueurMaxStatut = 20;
    public const int LongueurMaxNomFichier = 255;
    public const int LongueurMaxTypeContenu = 100;

    public static string CodeType(TypeDemandePro type) => type == TypeDemandePro.CreationAgence
        ? CodeTypeCreationAgence
        : CodeTypeVerificationNotaire;

    public static TypeDemandePro? ParserType(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        CodeTypeCreationAgence => TypeDemandePro.CreationAgence,
        CodeTypeVerificationNotaire => TypeDemandePro.VerificationNotaire,
        _ => null,
    };
}

public enum TypeDemandePro
{
    CreationAgence,
    VerificationNotaire,
}

public enum StatutDemandePro
{
    EnAttente,
    Acceptee,
    Refusee,
}

/// <summary>Identifie une demande : création d'agence (identifiant entier) ou vérification notaire (GUID de la demande).</summary>
public sealed record ReferenceDemandePro(TypeDemandePro Type, string Reference);

public sealed record RechercheDemandesPro(
    string? Texte,
    StatutDemandePro? Statut,
    int Page,
    int TaillePage);

/// <summary>Décision enregistrée par un administrateur (motif renseigné seulement en cas de refus).</summary>
public sealed record DecisionDemandePro(
    StatutDemandePro Statut,
    string? Motif,
    DateTimeOffset DateDecisionUtc);

public sealed record DemandeProResume(
    TypeDemandePro Type,
    string Reference,
    string DemandeurPrenom,
    string DemandeurNom,
    string EntiteNom,
    string? Localite,
    string? CodePostal,
    DateTimeOffset? DateDemandeUtc,
    StatutDemandePro Statut);

public sealed record CompteursDemandesPro(
    int EnAttente,
    int Acceptees,
    int Refusees);

public sealed record PageDemandesPro(
    IReadOnlyList<DemandeProResume> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    CompteursDemandesPro Compteurs);

public sealed record JustificatifDemandePro(
    int Id,
    string NomFichier,
    string TypeContenu,
    long Taille);

public sealed record DemandeProDetail(
    DemandeProResume Resume,
    string? DemandeurEmail,
    string? DemandeurTelephone,
    string? Description,
    string? NumeroBce,
    IReadOnlyList<JustificatifDemandePro> Justificatifs,
    DecisionDemandePro? Decision);

/// <summary>Contenu d'un justificatif, servi uniquement à un administrateur.</summary>
public sealed record FichierJustificatif(
    string NomFichier,
    string TypeContenu,
    byte[] Contenu);

public enum ResultatDecisionDemandePro
{
    Enregistree,
    DemandeIntrouvable,
    DejaTraitee,
}

/// <summary>Résultat d'une décision : coordonnées du demandeur pour l'e-mail, ou décision déjà enregistrée.</summary>
public sealed record SortieDecisionDemandePro(
    ResultatDecisionDemandePro Resultat,
    DecisionDemandePro? Decision,
    string? EmailDemandeur,
    string? PrenomDemandeur,
    string? EntiteNom);
