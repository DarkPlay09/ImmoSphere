using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Tableau de bord de l'administrateur et compteurs des badges du menu.</summary>
public interface ITableauDeBordAdminService
{
    Task<TableauDeBordAdmin> GetAsync(string currentIdentityUserId, CancellationToken cancellationToken = default);

    Task<CompteursAdmin> GetCompteursAsync(string currentIdentityUserId, CancellationToken cancellationToken = default);
}
