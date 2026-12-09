using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux données pour l'abonnement personnel d'un particulier et le contrôle d'accès Premium.</summary>
public interface IAbonnementPersonnelRepository
{
    Task<CompteAbonnement?> FindCompteAsync(string identityUserId, CancellationToken cancellationToken);

    /// <summary>Souscription active du compte (de son agence s'il est membre d'une agence, sinon personnelle).</summary>
    Task<SouscriptionAgence?> FindSouscriptionActivePourCompteAsync(
        CompteAbonnement compte,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<SouscriptionAgence?> FindSouscriptionActiveUtilisateurAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<SouscriptionAgence?> FindSouscriptionResilieeUtilisateurAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<int> CountAnnoncesPublieesActivesUtilisateurAsync(int utilisateurId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken);

    Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken);

    Task<bool> CreerSouscriptionSiAucuneActiveAsync(
        NouvelleSouscriptionPersonnelle souscription,
        CancellationToken cancellationToken);

    Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(
        int utilisateurId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<bool> ProlongerSouscriptionAsync(
        int souscriptionId,
        DateOnly dateFinLue,
        DateOnly nouvelleDateFin,
        CancellationToken cancellationToken);
}
