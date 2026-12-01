namespace ImmoSphere.Domain.Core.Avis;

/// <summary>
/// Agrégats bruts calculés en base sur les avis notés d'une agence : moyenne non arrondie
/// (<c>null</c> sans avis) et nombre d'avis pour chaque note présente.
/// </summary>
public record StatistiquesAvis(double? Moyenne, IReadOnlyList<RepartitionNote> Repartition);
