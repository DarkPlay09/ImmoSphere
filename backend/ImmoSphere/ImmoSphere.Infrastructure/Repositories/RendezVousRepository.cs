using System.Data;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class RendezVousRepository : IRendezVousRepository
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public RendezVousRepository(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<ResultatCreationRendezVous> CreateAsync(
        string identityUserId,
        int bienId,
        int disponibiliteId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        
        // 1. Identifier le demandeur
        var utilisateurId = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (utilisateurId is null)
        {
            return new(
                StatutCreationRendezVous.DemandeurIntrouvable);
        }
        
        // 2. Verrouiller le bien pour sérialiser les réservations
        var biens = await _context.Biens
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM bien
                 WHERE id_bien = {bienId}
                 FOR UPDATE
                 """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var bien = biens.SingleOrDefault();

        if (bien is null
            || bien.EstVisible != true
            || bien.EstBrouillon != false)
        {
            return new(
                StatutCreationRendezVous.BienIntrouvable);
        }

        if (bien.PublieParId is null)
        {
            return new(
                StatutCreationRendezVous.AnnonceurIndisponible);
        }

        if (bien.PublieParId == utilisateurId)
        {
            return new(
                StatutCreationRendezVous.PropreBien);
        }

        // 3. Verrouiller et récupérer le créneau demandé
        var disponibilites = await _context.Disponibilites
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM disponibilite
                 WHERE id_disponibilite = {disponibiliteId}
                   AND id_bien = {bienId}
                 FOR UPDATE
                 """)
            .ToListAsync(cancellationToken);

        var disponibilite =
            disponibilites.SingleOrDefault();

        if (disponibilite is null)
        {
            return new(
                StatutCreationRendezVous.CreneauIntrouvable);
        }

        // 4. Récupérer les statuts de disponibilité
        var statutLibreId = await _context.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Libre)
            .Select(s => s.Id)
            .SingleAsync(cancellationToken);

        var statutReserveId = await _context.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Reserve)
            .Select(s => s.Id)
            .SingleAsync(cancellationToken);

        if (disponibilite.StatutDisponibiliteId != statutLibreId
            || disponibilite.DureeMinutes <= 0)
        {
            return new(
                StatutCreationRendezVous.CreneauIndisponible);
        }

        // 5. Convertir l'horaire belge en UTC
        var debutUtc = HorairesVisite.ConvertirEnUtc(
            disponibilite.Date,
            disponibilite.Heure);

        if (debutUtc is null
            || debutUtc.Value <= _timeProvider.GetUtcNow().UtcDateTime)
        {
            return new(
                StatutCreationRendezVous.CreneauIndisponible);
        }

        var finUtc = debutUtc.Value.AddMinutes(
            disponibilite.DureeMinutes);

        // 6. Vérifier les chevauchements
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

        var chevauchement = rendezVousActifs.Any(r =>
            r.DateHeure < finUtc
            && (
                r.DureeMinutes is null
                || r.DureeMinutes <= 0
                || r.DateHeure.AddMinutes(r.DureeMinutes.Value)
                    > debutUtc.Value
            ));

        if (chevauchement)
        {
            return new(
                StatutCreationRendezVous.CreneauIndisponible);
        }

        // 7. Récupérer le statut initial du rendez-vous
        var statutProposeId = await _context.StatutsRendezVous
            .Where(s => s.Libelle == StatutsRendezVous.Propose)
            .Select(s => s.Id)
            .SingleAsync(cancellationToken);

        // Vérifier une dernière fois que le créneau est futur
        if (debutUtc.Value <= _timeProvider.GetUtcNow().UtcDateTime)
        {
            return new(
                StatutCreationRendezVous.CreneauIndisponible);
        }

        // 8. Créer le rendez-vous
        var rendezVous = new RendezVousEntity
        {
            BienId = bienId,
            ProposeParId = utilisateurId.Value,
            DisponibiliteId = disponibilite.Id,
            DateHeure = debutUtc.Value,
            DureeMinutes = disponibilite.DureeMinutes,
            StatutRendezVousId = statutProposeId
        };

        _context.RendezVous.Add(rendezVous);

        // 9. Bloquer immédiatement la disponibilité
        disponibilite.StatutDisponibiliteId = statutReserveId;

        // 10. Enregistrer les deux modifications
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new(
            StatutCreationRendezVous.Cree,
            rendezVous.Id);
    }
}