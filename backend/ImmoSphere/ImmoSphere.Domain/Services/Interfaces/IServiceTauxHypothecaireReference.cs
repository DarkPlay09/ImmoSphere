using ImmoSphere.Domain.Core.Financement;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IServiceTauxHypothecaireReference
{
    Task<ResultatTauxHypothecaireReference> ObtenirAsync(
        CancellationToken cancellationToken = default);
}