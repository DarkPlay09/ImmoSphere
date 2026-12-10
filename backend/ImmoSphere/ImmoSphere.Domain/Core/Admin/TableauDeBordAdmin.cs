namespace ImmoSphere.Domain.Core.Admin;

/// <summary>Constantes du tableau de bord administrateur.</summary>
public static class ReglesTableauDeBordAdmin
{
    /// <summary>Nombre de signalements récents affichés (annonces, avis et utilisateurs mêlés).</summary>
    public const int NombreSignalementsRecents = 3;
}

/// <summary>Compteurs des éléments à traiter, affichés sur le tableau de bord et dans les badges du menu.</summary>
public sealed record CompteursAdmin(
    int DemandesPro,
    int UtilisateursSignales,
    int AnnoncesSignalees,
    int AvisSignales);

public enum TypeSignalementRecent
{
    Annonce,
    Avis,
    Utilisateur,
}

/// <summary>Dernier signalement en attente d'un contenu ou d'un compte (une ligne par cible).</summary>
public sealed record SignalementRecent(
    TypeSignalementRecent Type,
    int CibleId,
    string Titre,
    string Motif,
    string? Commentaire,
    DateTimeOffset DateSignalementUtc,
    int NombreSignalements,
    PrioriteModeration Priorite);

public sealed record TableauDeBordAdmin(
    CompteursAdmin Compteurs,
    IReadOnlyList<DemandeProResume> DemandesRecentes,
    IReadOnlyList<SignalementRecent> SignalementsRecents);
