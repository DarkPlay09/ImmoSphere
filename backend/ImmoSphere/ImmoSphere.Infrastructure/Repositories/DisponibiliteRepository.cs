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

        return creneaux.Where(creneau =>
                HorairesVisite.ConvertirEnUtc(creneau.Date, creneau.Heure) is DateTime debutUtc
                && debutUtc > maintenant.UtcDateTime)
            .ToList();
    }
}