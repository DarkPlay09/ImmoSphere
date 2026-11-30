using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class DisponibiliteRepository : IDisponibiliteRepository
{
    private readonly ApplicationDbContext _context;
    
    public DisponibiliteRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<bool> IsPublishedBienAsync(int bienId, CancellationToken cancellationToken = default)
    {
        return _context.Biens.AnyAsync(
            bien => bien.Id == bienId
                    && bien.EstVisible == true
                    && bien.EstBrouillon == false,
            cancellationToken);
    }

    public async Task<IReadOnlyList<CreneauVisite>> GetDisponibilitesLibresAsync(int bienId, DateTimeOffset maintenant,
        CancellationToken cancellationToken = default)
    {
        var dateLocale = HorairesVisite.GetDateLocale(maintenant);

        var creneaux = await _context.Disponibilites
            .AsNoTracking()
            .Where(disponibilite =>
                disponibilite.BienId == bienId
                && disponibilite.Bien != null
                && disponibilite.Bien.EstVisible == true
                && disponibilite.Bien.EstBrouillon == false
                && disponibilite.Bien.PublieParId != null
                && disponibilite.StatutDisponibilite != null
                && disponibilite.StatutDisponibilite.Libelle == StatutsDisponibilite.Libre
                && disponibilite.Date >= dateLocale
                && disponibilite.DureeMinutes > 0)
            .OrderBy(disponibilite => disponibilite.Date)
            .ThenBy(disponibilite => disponibilite.Heure)
            .Select(disponibilite => new CreneauVisite(
                disponibilite.Id,
                disponibilite.Date,
                disponibilite.Heure,
                disponibilite.DureeMinutes))
            .ToListAsync(cancellationToken);

        if (creneaux.Count == 0)
        {
            return creneaux;
        }

        var rendezVousActifs = await _context.RendezVous
            .AsNoTracking()
            .Where(r =>
                r.BienId == bienId
                && r.StatutRendezVous != null
                && (
                    r.StatutRendezVous.Libelle
                    == StatutsRendezVous.Propose

                    || r.StatutRendezVous.Libelle
                    == StatutsRendezVous.Accepte
                ))
            .Select(r => new
            {
                r.DateHeure,
                r.DureeMinutes
            })
            .ToListAsync(cancellationToken);

        return creneaux
            .Where(creneau =>
            {
                var debutUtc = HorairesVisite.ConvertirEnUtc(
                    creneau.Date,
                    creneau.Heure);

                if (debutUtc is null
                    || debutUtc.Value <= maintenant.UtcDateTime)
                {
                    return false;
                }

                var finUtc = debutUtc.Value.AddMinutes(
                    creneau.DureeMinutes);

                return !rendezVousActifs.Any(r =>
                    HorairesVisite.Chevauche(
                        r.DateHeure,
                        r.DureeMinutes,
                        debutUtc.Value,
                        finUtc));
            })
            .ToList();
    }
}