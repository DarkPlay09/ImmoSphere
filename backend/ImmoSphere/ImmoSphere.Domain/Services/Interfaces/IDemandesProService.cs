using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Validation des demandes professionnelles par un administrateur (UC 39, US 39.1 et 39.2).</summary>
public interface IDemandesProService
{
    Task<PageDemandesPro> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default);

    Task<DemandeProDetail> GetDetailAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        CancellationToken cancellationToken = default);

    Task<FichierJustificatif> GetJustificatifAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        int justificatifId,
        CancellationToken cancellationToken = default);

    Task<DecisionDemandePro> AccepterAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        CancellationToken cancellationToken = default);

    Task<DecisionDemandePro> RefuserAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        string? motif,
        CancellationToken cancellationToken = default);
}
