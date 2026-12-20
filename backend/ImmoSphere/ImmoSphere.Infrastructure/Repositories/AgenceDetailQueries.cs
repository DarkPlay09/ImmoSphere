using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Requêtes de lecture dédiées au profil public d'une agence (UC37 : biens vendus, biens en vente/location, équipe).
/// Chaque méthode exécute une requête unique en <c>AsNoTracking</c> avec projection SQL, sans N+1.
/// </summary>
internal static class AgenceDetailQueries
{
    private const int NombreMaxBiensPublics = 6;

    internal static async Task<IReadOnlyList<BienVenduAgence>> ListBiensVendusRecentsAsync(
        ApplicationDbContext context,
        int agenceId,
        CancellationToken cancellationToken)
    {
        return await context.Biens
            .AsNoTracking()
            .Where(b =>
                b.Annonceur.AgenceId == agenceId
                && b.StatutPublication != StatutAnnonce.Brouillon
                && b.StatutPublication != StatutAnnonce.RetireeParModeration
                && b.EtatVente != null
                && b.EtatVente.Libelle == EtatsCommerciauxBien.Vendu)
            // PostgreSQL place les NULL en tête d'un tri décroissant : les biens datés passent d'abord.
            .OrderBy(b => (b.EtatCommercialModifieLeUtc ?? b.DatePublication) == null)
            .ThenByDescending(b => b.EtatCommercialModifieLeUtc ?? b.DatePublication)
            .ThenByDescending(b => b.Id)
            .Take(NombreMaxBiensPublics)
            .Select(b => new BienVenduAgence(
                b.Id,
                b.Titre ?? string.Empty,
                b.Images
                    .OrderBy(i => i.Ordre)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Chemin)
                    .FirstOrDefault(),
                b.TypeBien != null ? b.TypeBien.Libelle : string.Empty,
                b.Localite ?? string.Empty))
            .ToListAsync(cancellationToken);
    }

    internal static async Task<IReadOnlyList<BienDisponibleAgence>> ListBiensDisponiblesAsync(
        ApplicationDbContext context,
        int agenceId,
        CancellationToken cancellationToken)
    {
        return await AnnoncesActivesQuotaQuery
            .AnnoncesPublieesActives(context.Biens.AsNoTracking())
            .Where(b => b.Annonceur.AgenceId == agenceId)
            // PostgreSQL place les NULL en tête d'un tri décroissant : les biens datés passent d'abord.
            .OrderBy(b => b.DatePublication == null)
            .ThenByDescending(b => b.DatePublication)
            .ThenByDescending(b => b.Id)
            .Take(NombreMaxBiensPublics)
            .Select(b => new BienDisponibleAgence(
                b.Id,
                b.Titre ?? string.Empty,
                b.Images
                    .OrderBy(i => i.Ordre)
                    .ThenBy(i => i.Id)
                    .Select(i => i.Chemin)
                    .FirstOrDefault(),
                b.Prix,
                b.TypeBien != null ? b.TypeBien.Libelle : string.Empty,
                b.TypeTransaction != null ? b.TypeTransaction.Libelle : string.Empty,
                b.Localite ?? string.Empty,
                b.CodePostal))
            .ToListAsync(cancellationToken);
    }

    internal static async Task<IReadOnlyList<MembrePublicAgence>> ListEquipePubliqueAsync(
        ApplicationDbContext context,
        int agenceId,
        CancellationToken cancellationToken)
    {
        var lignes = await AgentsAgenceQuery.Agents(context, agenceId)
            .AsNoTracking()
            .Where(u => u.IdentityUser.EmailConfirmed)
            .Select(u => new
            {
                u.Id,
                u.Prenom,
                u.Nom,
                u.PhotoProfil,
                u.Telephone,
                EstGestionnaire = context.UserRoles.Any(ur => ur.UserId == u.IdentityUserId
                    && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.AgentGestionnaire)),
            })
            .OrderByDescending(m => m.EstGestionnaire)
            .ThenBy(m => m.Nom)
            .ThenBy(m => m.Prenom)
            .ThenBy(m => m.Id)
            .Take(ReferentielEquipeAgence.NombreMaxMembres)
            .ToListAsync(cancellationToken);

        return lignes
            .Select(m => new MembrePublicAgence(
                m.Id,
                m.Prenom.Trim(),
                m.Nom.Trim(),
                NormaliserOptionnel(m.PhotoProfil),
                NormaliserOptionnel(m.Telephone),
                m.EstGestionnaire))
            .ToList();
    }

    private static string? NormaliserOptionnel(string? valeur) =>
        string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}
