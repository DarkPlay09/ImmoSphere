using ImmoSphere.Domain.Core.Financement;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IFournisseurTauxHypothecaireReference
{
    Task<TauxHypothecaireReference> ObtenirDernierTauxAsync(
        CancellationToken cancellationToken = default);
}