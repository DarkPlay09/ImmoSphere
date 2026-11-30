namespace ImmoSphere.Api.Dtos.Avis;

/// <summary>
/// Paramètres bruts de <c>GET /api/agences/{agenceId}/avis</c>. Lus en texte, comme pour la liste
/// des agences, pour renvoyer un code d'erreur stable même quand <c>page</c> n'est pas un nombre.
/// </summary>
public class AvisQuery
{
    /// <summary>Entier ≥ 1 (1 par défaut).</summary>
    public string? Page { get; init; }

    /// <summary>Entier de 1 à 50 (10 par défaut).</summary>
    public string? PageSize { get; init; }
}
