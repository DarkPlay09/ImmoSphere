using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IAvisService
{
    /// <exception cref="Exceptions.PaginationAvisInvalideException">Si la page ou sa taille est hors limites.</exception>
    /// <exception cref="Exceptions.AgenceNotFoundException">Si l'agence n'existe pas.</exception>
    Task<PageAvis> GetByAgenceAsync(int agenceId, int page, int taillePage, CancellationToken cancellationToken = default);

    /// <summary>Avis reçus par le vendeur du bien (l'utilisateur qui l'a publié) ; page vide si le bien n'a pas de vendeur.</summary>
    /// <exception cref="Exceptions.PaginationAvisInvalideException">Si la page ou sa taille est hors limites.</exception>
    /// <exception cref="Exceptions.BienNotFoundException">Si le bien n'existe pas ou n'est pas publié.</exception>
    Task<PageAvis> GetByBienAsync(int bienId, int page, int taillePage, CancellationToken cancellationToken = default);
}
