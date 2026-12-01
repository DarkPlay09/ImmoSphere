using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

internal static class OccupationCreneaux
{
    internal sealed record Occupation(
        DateTime DateHeureUtc,
        int? DureeMinutes);

    internal static async Task<IReadOnlyList<Occupation>> ChargerAsync(
        ApplicationDbContext context,
        int bienId,
        CancellationToken cancellationToken = default)
    {
        var rendezVousActifs = context.RendezVous
            .AsNoTracking()
            .Where(r => r.BienId == bienId
                && r.StatutRendezVous != null
                && (r.StatutRendezVous.Libelle == StatutsRendezVous.Propose
                    || r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte))
            .Select(r => new
            {
                DateHeureUtc = r.DateHeure,
                r.DureeMinutes
            });

        var reservationsProvisoires = context.DemandesModificationRendezVous
            .AsNoTracking()
            .Where(d => d.RendezVous.BienId == bienId
                && d.Statut == StatutDemandeModificationRendezVous.EnAttente)
            .Select(d => new
            {
                DateHeureUtc = d.NouvelleDateHeureUtc,
                DureeMinutes = (int?)d.NouvelleDureeMinutes
            });

        var occupations = await rendezVousActifs
            .Concat(reservationsProvisoires)
            .ToListAsync(cancellationToken);

        return occupations
            .Select(o => new Occupation(o.DateHeureUtc, o.DureeMinutes))
            .ToList();
    }

    internal static bool Chevauche(
        IEnumerable<Occupation> occupations,
        DateTime debutUtc,
        DateTime finUtc)
    {
        return occupations.Any(occupation =>
            HorairesVisite.Chevauche(
                occupation.DateHeureUtc,
                occupation.DureeMinutes,
                debutUtc,
                finUtc));
    }
}
