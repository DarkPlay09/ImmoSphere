namespace ImmoSphere.Domain.Core.Admin;

/// <summary>Constantes et référentiels stables de la modération administrateur (UC 32, 33, 34).</summary>
public static class ReglesModerationAdmin
{
    /// <summary>Priorité haute à partir de 2 signalements non traités sur le même contenu ou utilisateur (règle 12).</summary>
    public const int SeuilPrioriteHaute = 2;

    public const int LongueurMaxRecherche = 100;
    public const int LongueurMaxMotif = 1000;
    public const int LongueurMaxCommentaireSignalement = 500;
    public const int LongueurMaxCodeMotif = 50;
    public const int LongueurMaxStatutSignalement = 30;

    public const int DureeSuspensionMinJours = 1;
    public const int DureeSuspensionMaxJours = 365;

    public const int TaillePageParDefaut = 10;
    public const int TaillePageMax = 50;

    public const string StatutSignalementEnAttente = "EN_ATTENTE";
    public const string StatutSignalementTraite = "TRAITE";
    public const string StatutSignalementAnnonceRetiree = "ANNONCE_RETIREE";

    public const string TypeSuspensionTemporaire = "TEMPORAIRE";
    public const string TypeSuspensionDefinitive = "DEFINITIVE";

    public static PrioriteModeration EvaluerPriorite(int nombreSignalementsEnAttente) =>
        nombreSignalementsEnAttente >= SeuilPrioriteHaute
            ? PrioriteModeration.Haute
            : PrioriteModeration.Normale;
}

public enum TypeCompteAdmin
{
    Client,
    ProprietaireParticulier,
    AgentImmobilier,
    Notaire,
    Administrateur,
}

public enum TypeSuspension
{
    Temporaire,
    Definitive,
}

public enum StatutCompteAdmin
{
    Actif,
    SuspenduTemporairement,
    SuspenduDefinitivement,
}

public enum FiltreStatutUtilisateur
{
    Tous,
    Actifs,
    Suspendus,
}

public enum FiltreSignalementUtilisateur
{
    Tous,
    Signales,
    HautePriorite,
    Aucun,
}

public enum TriUtilisateurAdmin
{
    Recents,
    Anciens,
    Signalements,
    Nom,
}

public sealed record RechercheUtilisateursAdmin(
    string? Texte,
    FiltreStatutUtilisateur Statut,
    FiltreSignalementUtilisateur Signalements,
    TypeCompteAdmin? TypeCompte,
    TriUtilisateurAdmin Tri,
    int Page,
    int TaillePage);

public sealed record SuspensionActive(
    int Id,
    TypeSuspension Type,
    string Motif,
    DateTimeOffset DateDebutUtc,
    DateTimeOffset? DateFinUtc);

public sealed record HistoriqueSuspension(
    int Id,
    TypeSuspension Type,
    string Motif,
    DateTimeOffset DateDebutUtc,
    DateTimeOffset? DateFinUtc,
    DateTimeOffset? DateLeveeUtc);

public sealed record SignalementUtilisateur(
    int Id,
    string Motif,
    string? Commentaire,
    DateTimeOffset DateSignalementUtc,
    string Statut);

public sealed record AvertissementUtilisateur(
    int Id,
    string Message,
    DateTimeOffset DateEnvoiUtc);

public sealed record UtilisateurAdminResume(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    TypeCompteAdmin TypeCompte,
    bool EstVerifie,
    StatutCompteAdmin StatutCompte,
    DateTimeOffset? DateFinSuspensionUtc,
    int NombreSignalementsEnAttente,
    int NombreSignalementsTotal,
    PrioriteModeration Priorite,
    DateTimeOffset? DateInscriptionUtc);

public sealed record CompteursUtilisateursAdmin(
    int Total,
    int Actifs,
    int Suspendus,
    int SignalesEnAttente);

public sealed record PageUtilisateursAdmin(
    IReadOnlyList<UtilisateurAdminResume> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    CompteursUtilisateursAdmin Compteurs);

public sealed record UtilisateurAdminDetail(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    string? Telephone,
    TypeCompteAdmin TypeCompte,
    IReadOnlyList<string> Roles,
    bool EstAdministrateur,
    bool EstVerifie,
    string? AgenceNom,
    DateTimeOffset? DateInscriptionUtc,
    StatutCompteAdmin StatutCompte,
    SuspensionActive? SuspensionActive,
    IReadOnlyList<SignalementUtilisateur> Signalements,
    IReadOnlyList<AvertissementUtilisateur> Avertissements,
    IReadOnlyList<HistoriqueSuspension> HistoriqueSuspensions);

public sealed record CibleModerationUtilisateur(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    bool EstAdministrateur);

public enum ResultatSuspensionUtilisateur
{
    Suspendu,
    UtilisateurIntrouvable,
    AdministrateurInterdit,
    DejaSuspendu,
}

public enum ResultatReactivationUtilisateur
{
    Reactive,
    UtilisateurIntrouvable,
    NonSuspendu,
}
