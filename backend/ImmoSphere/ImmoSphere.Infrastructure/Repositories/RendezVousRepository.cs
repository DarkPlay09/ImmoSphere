using System.Data;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class RendezVousRepository : IRendezVousRepository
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
            || bien.StatutPublication != StatutAnnonce.Publiee)
        {
            return new(
                StatutCreationRendezVous.BienIntrouvable);
        }

        if (bien.AnnonceurId == utilisateurId)
        {
            return new(
                StatutCreationRendezVous.PropreBien);
        }
        
        if (!await AutoriseVisitesAsync(
                bien.Id,
                cancellationToken))
        {
            return new ResultatCreationRendezVous(
                StatutCreationRendezVous.BienIndisponible);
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
        var occupations = await OccupationCreneaux.ChargerAsync(
            _context,
            bienId,
            cancellationToken);

        if (OccupationCreneaux.Chevauche(
                occupations,
                debutUtc.Value,
                finUtc))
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
                && r.Bien.AnnonceurId == utilisateurId);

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
                r.Bien != null && r.Bien.Annonceur != null
                ? r.Bien.Annonceur.Prenom
                : null,
                r.Bien != null && r.Bien.Annonceur != null
                    ? r.Bien.Annonceur.Nom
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
                    : null,
                r.DemandesModification.Any(d =>
                    d.Statut == StatutDemandeModificationRendezVous.EnAttente)))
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
        if (bien.AnnonceurId != utilisateurId)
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

        if (accepter && !await AutoriseVisitesAsync(
                bien.Id,
                cancellationToken))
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
        if (await CreneauUtiliseParAutreAsync(
                disponibiliteId, null, rendezVous.Id, cancellationToken))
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

    public async Task<ResultatPropositionModification> ProposerModificationAsync(
        string identityUserId,
        int rendezVousId,
        int nouvelleDisponibiliteId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var utilisateurId = await FindUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

        if (utilisateurId is null)
        {
            return new(StatutPropositionModification.DemandeurIntrouvable);
        }

        var bienId = await _context.RendezVous
            .AsNoTracking()
            .Where(r => r.Id == rendezVousId)
            .Select(r => r.BienId)
            .SingleOrDefaultAsync(cancellationToken);

        if (bienId is null)
        {
            return new(StatutPropositionModification.RendezVousIntrouvable);
        }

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
            return new(StatutPropositionModification.RendezVousIntrouvable);
        }
        

        var rendezVous = await _context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleOrDefaultAsync(
                r => r.Id == rendezVousId && r.BienId == bien.Id,
                cancellationToken);

        if (rendezVous is null)
        {
            return new(StatutPropositionModification.RendezVousIntrouvable);
        }

        if (utilisateurId != rendezVous.ProposeParId
            && utilisateurId != bien.AnnonceurId)
        {
            return new(StatutPropositionModification.Interdit);
        }

        if (!await AutoriseVisitesAsync(
                bien.Id,
                cancellationToken))
        {
            return new ResultatPropositionModification(
                StatutPropositionModification.EtatInvalide);
        }

        var annonceurId = bien.AnnonceurId;

        if (rendezVous.ProposeParId is not int clientId
            || clientId == annonceurId)
        {
            return new(StatutPropositionModification.EtatInvalide);
        }

        var initiateurId = utilisateurId.Value;
        var destinataireId = initiateurId == clientId
            ? annonceurId
            : clientId;

        if (rendezVous.StatutRendezVous?.Libelle != StatutsRendezVous.Accepte)
        {
            return new(StatutPropositionModification.RendezVousNonConfirme);
        }

        if (rendezVous.DisponibiliteId is not int ancienneDisponibiliteId
            || rendezVous.DureeMinutes is not int ancienneDuree
            || ancienneDuree <= 0)
        {
            return new(StatutPropositionModification.EtatInvalide);
        }

        var maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;

        if (rendezVous.DateHeure - maintenantUtc
            <= ReglesModificationRendezVous.DelaiMinimumAvantVisite)
        {
            return new(StatutPropositionModification.DelaiModificationDepasse);
        }

        var demandeEnCours = await _context.DemandesModificationRendezVous
            .AnyAsync(d =>
                d.RendezVousId == rendezVousId
                && d.Statut == StatutDemandeModificationRendezVous.EnAttente,
                cancellationToken);

        if (demandeEnCours)
        {
            return new(StatutPropositionModification.DemandeDejaEnCours);
        }

        if (ancienneDisponibiliteId == nouvelleDisponibiliteId)
        {
            return new(StatutPropositionModification.CreneauIdentique);
        }

        var disponibilites = await _context.Disponibilites
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM disponibilite
                 WHERE id_bien = {bien.Id}
                   AND (
                       id_disponibilite = {ancienneDisponibiliteId}
                       OR id_disponibilite = {nouvelleDisponibiliteId}
                   )
                 ORDER BY id_disponibilite
                 FOR UPDATE
                 """)
            .ToListAsync(cancellationToken);

        var ancienneDisponibilite = disponibilites
            .SingleOrDefault(d => d.Id == ancienneDisponibiliteId);

        var nouvelleDisponibilite = disponibilites
            .SingleOrDefault(d => d.Id == nouvelleDisponibiliteId);

        if (ancienneDisponibilite is null)
        {
            return new(StatutPropositionModification.EtatInvalide);
        }

        if (nouvelleDisponibilite is null)
        {
            return new(StatutPropositionModification.CreneauIntrouvable);
        }

        var statutsDisponibilite = await _context.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Libre
                        || s.Libelle == StatutsDisponibilite.Reserve)
            .ToDictionaryAsync(s => s.Libelle, s => s.Id, cancellationToken);

        var statutLibreId = statutsDisponibilite[StatutsDisponibilite.Libre];
        var statutReserveId = statutsDisponibilite[StatutsDisponibilite.Reserve];

        if (ancienneDisponibilite.StatutDisponibiliteId != statutReserveId)
        {
            return new(StatutPropositionModification.EtatInvalide);
        }

        if (nouvelleDisponibilite.StatutDisponibiliteId != statutLibreId
            || nouvelleDisponibilite.DureeMinutes <= 0)
        {
            return new(StatutPropositionModification.CreneauIndisponible);
        }

        var ancienDebutUtc = HorairesVisite.ConvertirEnUtc(
            ancienneDisponibilite.Date,
            ancienneDisponibilite.Heure);

        if (ancienDebutUtc != rendezVous.DateHeure
            || ancienneDisponibilite.DureeMinutes != ancienneDuree)
        {
            return new(StatutPropositionModification.EtatInvalide);
        }

        var nouveauDebutUtc = HorairesVisite.ConvertirEnUtc(
            nouvelleDisponibilite.Date,
            nouvelleDisponibilite.Heure);

        if (nouveauDebutUtc is null)
        {
            return new(StatutPropositionModification.CreneauIndisponible);
        }

        var nouvelleDuree = nouvelleDisponibilite.DureeMinutes;
        var nouvelleFinUtc = nouveauDebutUtc.Value.AddMinutes(nouvelleDuree);

        var validation = ReglesModificationRendezVous.VerifierProposition(
            rendezVous.StatutRendezVous?.Libelle,
            demandeEnCours,
            ancienneDisponibiliteId,
            nouvelleDisponibiliteId,
            rendezVous.DateHeure,
            nouveauDebutUtc.Value,
            maintenantUtc);

        if (validation != StatutPropositionModification.Autorisee)
        {
            return new(validation);
        }

        var occupations = await OccupationCreneaux.ChargerAsync(
            _context,
            bien.Id,
            cancellationToken);

        if (OccupationCreneaux.Chevauche(
                occupations,
                nouveauDebutUtc.Value,
                nouvelleFinUtc))
        {
            return new(StatutPropositionModification.CreneauIndisponible);
        }

        maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;

        validation = ReglesModificationRendezVous.VerifierProposition(
            rendezVous.StatutRendezVous?.Libelle,
            demandeEnCours,
            ancienneDisponibiliteId,
            nouvelleDisponibiliteId,
            rendezVous.DateHeure,
            nouveauDebutUtc.Value,
            maintenantUtc);

        if (validation != StatutPropositionModification.Autorisee)
        {
            return new(validation);
        }

        var expirationUtc = ReglesModificationRendezVous.CalculerExpiration(
            rendezVous.DateHeure,
            nouveauDebutUtc.Value,
            maintenantUtc);

        var demande = new DemandeModificationRendezVousEntity
        {
            RendezVousId = rendezVous.Id,
            InitiateurId = initiateurId,
            DestinataireId = destinataireId,
            AncienneDisponibiliteId = ancienneDisponibiliteId,
            NouvelleDisponibiliteId = nouvelleDisponibiliteId,
            AncienneDateHeureUtc = rendezVous.DateHeure,
            AncienneDureeMinutes = ancienneDuree,
            NouvelleDateHeureUtc = nouveauDebutUtc.Value,
            NouvelleDureeMinutes = nouvelleDuree,
            CreeLeUtc = maintenantUtc,
            ExpireLeUtc = expirationUtc,
            Statut = StatutDemandeModificationRendezVous.EnAttente
        };

        _context.DemandesModificationRendezVous.Add(demande);
        nouvelleDisponibilite.StatutDisponibiliteId = statutReserveId;

        AjouterNotificationRendezVous(
            rendezVous.Id,
            destinataireId,
            bien.Titre,
            "Nouvelle proposition de rendez-vous",
            $"""
             L'autre participant a proposé de déplacer votre visite.

             Créneau actuel :
             {FormaterDateNotification(demande.AncienneDateHeureUtc)}
             Durée : {demande.AncienneDureeMinutes} minutes.

             Nouveau créneau proposé :
             {FormaterDateNotification(demande.NouvelleDateHeureUtc)}
             Durée : {demande.NouvelleDureeMinutes} minutes.

             La proposition expire le :
             {FormaterDateNotification(demande.ExpireLeUtc)}

             Vous pouvez accepter ou refuser cette proposition depuis votre espace personnel.
             La visite initiale reste confirmée jusqu'à votre acceptation.
             """,
            maintenantUtc);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(
            StatutPropositionModification.Creee,
            new DemandeModificationRendezVous(
                demande.Id,
                demande.RendezVousId,
                demande.InitiateurId,
                demande.DestinataireId,
                demande.AncienneDisponibiliteId,
                demande.NouvelleDisponibiliteId,
                demande.AncienneDateHeureUtc,
                demande.AncienneDureeMinutes,
                demande.NouvelleDateHeureUtc,
                demande.NouvelleDureeMinutes,
                demande.CreeLeUtc,
                demande.ExpireLeUtc,
                demande.Statut,
                demande.TraiteeLeUtc));
    }
    
    private async Task<bool> AutoriseVisitesAsync(
        int bienId,
        CancellationToken cancellationToken)
    {
        var etat = await _context.Biens
            .AsNoTracking()
            .Where(b => b.Id == bienId)
            .Select(b => b.EtatVente != null
                ? b.EtatVente.Libelle
                : null)
            .SingleAsync(cancellationToken);

        return EtatsCommerciauxBien.AutoriseVisites(etat);
    }
}
