using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Quota de publication (I2) : mêmes définitions que la page Abonnement de l'agence.</summary>
public partial class BienRepository
{
    public async Task<DonneesQuotaPublicationAnnonce?> GetPublicationQuotaDataAsync(
        string identityUserId,
        DateOnly currentDate,
        CancellationToken cancellationToken)
    {
        var profile = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Id, u.AgenceId })
            .SingleOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            return null;
        }

        var published = _context.Biens
            .AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.Publiee);
        published = profile.AgenceId is int agencyId
            ? published.Where(b => b.Annonceur.AgenceId == agencyId)
            : published.Where(b => b.AnnonceurId == profile.Id);

        int publishedCount = await published.CountAsync(cancellationToken);

        // La souscription de l'agence est celle d'un de ses membres (comme AbonnementAgenceRepository).
        string? subscriptionName = await _context.Souscriptions
            .AsNoTracking()
            .Where(s => (profile.AgenceId != null
                    ? s.Utilisateur != null && s.Utilisateur.AgenceId == profile.AgenceId
                    : s.UtilisateurId == profile.Id)
                && s.StatutSouscription != null
                && s.StatutSouscription.Libelle == RegleAbonnementAgence.StatutActif
                && (s.DateDebut == null || s.DateDebut <= currentDate)
                && (s.DateFin == null || s.DateFin >= currentDate)
                && s.Abonnement != null)
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => s.Abonnement!.Nom)
            .FirstOrDefaultAsync(cancellationToken);

        return new DonneesQuotaPublicationAnnonce(profile.AgenceId is not null, publishedCount, subscriptionName);
    }
}
