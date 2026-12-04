using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture de l'équipe d'une agence (UC26, US 26.2).</summary>
public interface IEquipeAgenceRepository
{
    /// <summary>
    /// Agents rattachés à l'agence (gestionnaires d'abord, puis par nom), filtrés par la base,
    /// avec le nombre de biens dont chacun est l'annonceur.
    /// </summary>
    Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
        int agenceId,
        RechercheEquipeAgence recherche,
        int limite,
        CancellationToken cancellationToken);
}
