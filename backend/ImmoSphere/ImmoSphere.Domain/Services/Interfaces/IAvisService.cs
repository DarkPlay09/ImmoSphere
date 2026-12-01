using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IAvisService
{
    /// <exception cref="Exceptions.PaginationAvisInvalideException">Si la page ou sa taille est hors limites.</exception>
    /// <exception cref="Exceptions.AgenceNotFoundException">Si l'agence n'existe pas.</exception>
    Task<PageAvis> GetByAgenceAsync(int agenceId, int page, int taillePage, CancellationToken cancellationToken = default);
}
