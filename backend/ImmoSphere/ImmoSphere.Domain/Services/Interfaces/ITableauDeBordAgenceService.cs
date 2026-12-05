using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Tableau de bord de l'agence de l'agent gestionnaire connecté (UC26, US 26.9).</summary>
public interface ITableauDeBordAgenceService
{
    Task<TableauDeBordAgence> GetTableauDeBordAsync(string identityUserId, CancellationToken cancellationToken);
}
