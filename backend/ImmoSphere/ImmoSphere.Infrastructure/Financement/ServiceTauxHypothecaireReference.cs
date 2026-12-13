using ImmoSphere.Domain.Core.Financement;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Infrastructure.Financement;

public sealed class ServiceTauxHypothecaireReference(
    IFournisseurTauxHypothecaireReference fournisseur,
    CacheTauxHypothecaireReference cache)
    : IServiceTauxHypothecaireReference
{
    public Task<ResultatTauxHypothecaireReference> ObtenirAsync(
        CancellationToken cancellationToken = default)
    {
        return cache.ObtenirAsync(
            fournisseur,
            cancellationToken);
    }
}