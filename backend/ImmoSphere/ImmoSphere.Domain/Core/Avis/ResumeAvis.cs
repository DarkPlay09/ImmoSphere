namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Note moyenne, nombre d'avis et répartition des notes d'une agence, sur tous ses avis.</summary>
public class ResumeAvis
{
    /// <summary>Arrondie par <see cref="Avis.NoteMoyenne.Arrondir"/> ; <c>null</c> sans avis.</summary>
    public double? NoteMoyenne { get; init; }

    public int NombreAvis { get; init; }

    /// <summary>Toujours les notes de 5 à 1, avec 0 pour une note sans avis.</summary>
    public IReadOnlyList<RepartitionNote> Repartition { get; init; } = [];
}
