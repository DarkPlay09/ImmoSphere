namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Une page d'avis d'une agence, avec le résumé de tous ses avis.</summary>
public class PageAvis
{
    public ResumeAvis Resume { get; init; } = new();

    /// <summary>Numéro de la page demandée, à partir de 1.</summary>
    public int Page { get; init; }

    public int TaillePage { get; init; }

    /// <summary>Avis de la page, du plus récent au plus ancien ; vide au-delà de la dernière page.</summary>
    public IReadOnlyList<AvisAgence> Avis { get; init; } = [];
}
