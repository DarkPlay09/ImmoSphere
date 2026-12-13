using ImmoSphere.Domain.Core.Financement;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IFournisseurTauxHypothecairesBancaires
{
    Task<IReadOnlyList<TauxHypothecaireBancaire>>
        ObtenirTauxAsync(
            CancellationToken cancellationToken = default);
}