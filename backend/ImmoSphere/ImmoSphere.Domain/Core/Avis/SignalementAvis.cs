namespace ImmoSphere.Domain.Core.Avis;

/// <summary>
/// Signalement d'un avis par un utilisateur connecté (US 9.3) ou un gestionnaire d'agence (US 23.2).
/// L'identité de l'auteur du signalement n'est pas exposée dans ce modèle.
/// </summary>
public sealed record SignalementAvis(
    int Id,
    int AvisId,
    string Motif,
    string? Commentaire,
    DateTime DateSignalement,
    string Statut);

/// <summary>Informations minimales d'un avis noté, utilisées pour vérifier les règles de signalement.</summary>
public sealed record CibleSignalementAvis(
    int AvisId,
    int? AuteurAvisId,
    int? AgenceIdEvaluee);

/// <summary>Motifs prédéfinis, statut initial et limites de saisie d'un signalement d'avis.</summary>
public static class ReferentielSignalementAvis
{
    public const int LongueurMaxCommentaire = 500;
    public const int LongueurMaxMotif = 50;
    public const int LongueurMaxStatut = 30;

    /// <summary>Statut initial d'un signalement, en attente de modération (UC 34).</summary>
    public const string StatutEnAttente = "EN_ATTENTE";

    public const string MotifProposInappropries = "INAPPROPRIATE_LANGUAGE";
    public const string MotifFaussesInformations = "FALSE_INFORMATION";
    public const string MotifSpam = "SPAM";
    public const string MotifDonneesPersonnelles = "PERSONAL_DATA";
    public const string MotifHorsSujet = "OFF_TOPIC";
    public const string MotifAutre = "OTHER";

    /// <summary>Codes stables des motifs prédéfinis, traduits par le front.</summary>
    public static readonly IReadOnlyList<string> MotifsValides =
    [
        MotifProposInappropries,
        MotifFaussesInformations,
        MotifSpam,
        MotifDonneesPersonnelles,
        MotifHorsSujet,
        MotifAutre,
    ];

    private static readonly HashSet<string> EnsembleMotifs =
        new(MotifsValides, StringComparer.Ordinal);

    /// <summary>Vérifie qu'un code de motif normalisé appartient à la liste prédéfinie.</summary>
    public static bool EstMotifValide(string motif) => EnsembleMotifs.Contains(motif);
}
