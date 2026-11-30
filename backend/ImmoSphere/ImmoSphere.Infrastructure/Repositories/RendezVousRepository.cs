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
        var utilisateurId = await FindUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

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
            HorairesVisite.Chevauche(
                r.DateHeure,
                r.DureeMinutes,
                debutUtc.Value,
                finUtc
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
    
    public Task<int?> FindUtilisateurIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        return _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }
    
    public Task<IReadOnlyList<RendezVousResume>> GetMesDemandesAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.RendezVous
            .AsNoTracking()
            .Where(r => r.ProposeParId == utilisateurId);

        return LireRendezVousAsync(query, cancellationToken);
    }
    
    public Task<IReadOnlyList<RendezVousResume>> GetDemandesRecuesAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default)
    {
        var query = _context.RendezVous
            .AsNoTracking()
            .Where(r =>
                r.Bien != null
                && r.Bien.PublieParId == utilisateurId);

        return LireRendezVousAsync(query, cancellationToken);
    }
    
    private static async Task<IReadOnlyList<RendezVousResume>>
        LireRendezVousAsync(
            IQueryable<RendezVousEntity> query,
            CancellationToken cancellationToken)
    {
        return await query
            .OrderByDescending(r => r.DateHeure)
            .ThenByDescending(r => r.Id)
            .Select(r => new RendezVousResume(
                r.Id,
                r.BienId,
                r.Bien != null
                    ? r.Bien.Titre
                    : null,
                r.DisponibiliteId,
                r.DateHeure,
                r.DureeMinutes,
                r.StatutRendezVous != null
                    ? r.StatutRendezVous.Libelle
                    : null,
                r.ProposePar != null
                    ? r.ProposePar.Prenom
                    : null,
                r.ProposePar != null
                    ? r.ProposePar.Nom
                    : null,
                r.Bien != null && r.Bien.PubliePar != null
                ? r.Bien.PubliePar.Prenom
                : null,
                r.Bien != null && r.Bien.PubliePar != null
                    ? r.Bien.PubliePar.Nom
                    : null, 
                r.Bien != null
                    ? r.Bien.Images
                        .OrderBy(i => i.Ordre)
                        .ThenBy(i => i.Id)
                        .Select(i => i.Chemin)
                        .FirstOrDefault()
                    : null,
                r.Bien != null && r.Bien.TypeBien != null
                    ? r.Bien.TypeBien.Libelle
                    : null,
                r.Bien != null ? r.Bien.Localite : null,
                r.Bien != null ? r.Bien.CodePostal : null,
                r.Bien != null && r.Bien.EstAdresseConfidentielle == false
                    ? r.Bien.Rue
                    : null,
                r.Bien != null && r.Bien.EstAdresseConfidentielle == false
                        ? r.Bien.Numero
                        : null))
            .ToListAsync(cancellationToken);
    }
    
    public async Task<StatutTraitementRendezVous> TraiterAsync(
    string identityUserId,
    int rendezVousId,
    bool accepter,
    CancellationToken cancellationToken = default)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);

    // 1. Identifier l'utilisateur
    var utilisateurId = await FindUtilisateurIdAsync(
        identityUserId,
        cancellationToken);

    if (utilisateurId is null)
    {
        return StatutTraitementRendezVous.DemandeurIntrouvable;
    }

    // 2. Identifier le bien concerné
    var bienId = await _context.RendezVous
        .AsNoTracking()
        .Where(r => r.Id == rendezVousId)
        .Select(r => r.BienId)
        .SingleOrDefaultAsync(cancellationToken);

    if (bienId is null)
    {
        return StatutTraitementRendezVous.Introuvable;
    }

    // 3. Verrouiller le bien
    var biens = await _context.Biens
        .FromSqlInterpolated(
            $"""
             SELECT *
             FROM bien
             WHERE id_bien = {bienId.Value}
             FOR UPDATE
             """)
        .AsNoTracking()
        .ToListAsync(cancellationToken);

    var bien = biens.SingleOrDefault();

    if (bien is null)
    {
        return StatutTraitementRendezVous.Introuvable;
    }

    // 4. Vérifier les droits de l'annonceur
    if (bien.PublieParId != utilisateurId)
    {
        return StatutTraitementRendezVous.Interdit;
    }

    // 5. Relire le rendez-vous après verrouillage
    var rendezVous = await _context.RendezVous
        .SingleOrDefaultAsync(
            r => r.Id == rendezVousId
                && r.BienId == bien.Id,
            cancellationToken);

    if (rendezVous is null)
    {
        return StatutTraitementRendezVous.Introuvable;
    }

    // 6. Récupérer les statuts nécessaires
    var statuts = await _context.StatutsRendezVous
        .Where(s =>
            s.Libelle == StatutsRendezVous.Propose
            || s.Libelle == StatutsRendezVous.Accepte
            || s.Libelle == StatutsRendezVous.Refuse)
        .ToDictionaryAsync(
            s => s.Libelle,
            s => s.Id,
            cancellationToken);

    var statutProposeId =
        statuts[StatutsRendezVous.Propose];

    var statutCibleId = accepter
        ? statuts[StatutsRendezVous.Accepte]
        : statuts[StatutsRendezVous.Refuse];

    // 7. Rendre l'opération idempotente
    if (rendezVous.StatutRendezVousId == statutCibleId)
    {
        return StatutTraitementRendezVous.Traite;
    }

    // Seuls les rendez-vous proposés peuvent être traités
    if (rendezVous.StatutRendezVousId != statutProposeId)
    {
        return StatutTraitementRendezVous.EtatInvalide;
    }

    // Une visite passée ne peut plus être acceptée
    if (accepter
        && rendezVous.DateHeure <=
            _timeProvider.GetUtcNow().UtcDateTime)
    {
        return StatutTraitementRendezVous.EtatInvalide;
    }

    if (accepter && rendezVous.DureeMinutes is null or <= 0)
    {
        return StatutTraitementRendezVous.EtatInvalide;
    }

    // 8. Vérifier le créneau associé
    if (rendezVous.DisponibiliteId is not int disponibiliteId)
    {
        return StatutTraitementRendezVous.CreneauIndisponible;
    }

    var disponibilites = await _context.Disponibilites
        .FromSqlInterpolated(
            $"""
             SELECT *
             FROM disponibilite
             WHERE id_disponibilite = {disponibiliteId}
               AND id_bien = {bien.Id}
             FOR UPDATE
             """)
        .ToListAsync(cancellationToken);

    var disponibilite = disponibilites.SingleOrDefault();

    if (disponibilite is null)
    {
        return StatutTraitementRendezVous.CreneauIndisponible;
    }

    var statutReserveId = await _context.StatutsDisponibilite
        .Where(s => s.Libelle == StatutsDisponibilite.Reserve)
        .Select(s => s.Id)
        .SingleAsync(cancellationToken);

    if (disponibilite.StatutDisponibiliteId != statutReserveId)
    {
        return StatutTraitementRendezVous.CreneauIndisponible;
    }

    // Vérification supplémentaire de cohérence
    var autreRendezVousActif = await _context.RendezVous
        .AnyAsync(
            r => r.Id != rendezVous.Id
                && r.DisponibiliteId == disponibiliteId
                && (
                    r.StatutRendezVousId == statutProposeId
                    || r.StatutRendezVousId ==
                        statuts[StatutsRendezVous.Accepte]
                ),
            cancellationToken);

    if (autreRendezVousActif)
    {
        return StatutTraitementRendezVous.CreneauIndisponible;
    }

    // 9. Libérer le créneau uniquement en cas de refus
    if (!accepter)
    {
        var statutLibreId = await _context.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Libre)
            .Select(s => s.Id)
            .SingleAsync(cancellationToken);

        disponibilite.StatutDisponibiliteId = statutLibreId;
    }

    // 10. Enregistrer la décision
    rendezVous.StatutRendezVousId = statutCibleId;

    await _context.SaveChangesAsync(cancellationToken);

    await transaction.CommitAsync(cancellationToken);

    return StatutTraitementRendezVous.Traite;
}
}