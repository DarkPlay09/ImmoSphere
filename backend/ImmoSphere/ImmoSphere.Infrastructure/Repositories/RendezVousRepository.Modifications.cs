using System.Data;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class RendezVousRepository
{
    public async Task<ConsultationModificationsRendezVous> ConsulterModificationsAsync(
        string identityUserId,
        int rendezVousId,
        CancellationToken cancellationToken = default)
    {
        var utilisateurId = await FindUtilisateurIdAsync(identityUserId, cancellationToken)
            ?? throw new UnauthorizedAccessException("Profil utilisateur introuvable.");

        var participants = await _context.RendezVous.AsNoTracking()
            .Where(r => r.Id == rendezVousId)
            .Select(r => new
            {
                ClientId = r.ProposeParId,
                AnnonceurId = r.Bien != null ? (int?)r.Bien.AnnonceurId : null
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("Rendez-vous introuvable.");

        if (utilisateurId != participants.ClientId && utilisateurId != participants.AnnonceurId)
        {
            throw new UnauthorizedAccessException("Vous ne pouvez pas consulter ce rendez-vous.");
        }

        var demandes = await _context.DemandesModificationRendezVous.AsNoTracking()
            .Where(d => d.RendezVousId == rendezVousId
                && (d.InitiateurId == utilisateurId || d.DestinataireId == utilisateurId))
            .OrderByDescending(d => d.CreeLeUtc)
            .ThenByDescending(d => d.Id)
            .Select(d => new DemandeModificationRendezVous(
                d.Id, d.RendezVousId, d.InitiateurId, d.DestinataireId,
                d.AncienneDisponibiliteId, d.NouvelleDisponibiliteId,
                d.AncienneDateHeureUtc, d.AncienneDureeMinutes,
                d.NouvelleDateHeureUtc, d.NouvelleDureeMinutes,
                d.CreeLeUtc, d.ExpireLeUtc, d.Statut, d.TraiteeLeUtc))
            .ToListAsync(cancellationToken);

        return new(utilisateurId, _timeProvider.GetUtcNow().UtcDateTime, demandes);
    }

    public async Task<StatutTraitementModification> TraiterModificationAsync(
        string identityUserId,
        int rendezVousId,
        int modificationId,
        bool accepter,
        CancellationToken cancellationToken = default)
    {
        var utilisateurId = await FindUtilisateurIdAsync(identityUserId, cancellationToken);
        if (utilisateurId is null)
        {
            return StatutTraitementModification.DemandeurIntrouvable;
        }

        return await TraiterModificationInterneAsync(
            rendezVousId, modificationId, utilisateurId.Value, accepter, cancellationToken);
    }

    public async Task<IReadOnlyList<int>> ExpirerModificationsAsync(
        CancellationToken cancellationToken = default)
    {
        var maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var demandes = await _context.DemandesModificationRendezVous.AsNoTracking()
            .Where(d => d.Statut == StatutDemandeModificationRendezVous.EnAttente
                && d.ExpireLeUtc <= maintenantUtc)
            .OrderBy(d => d.ExpireLeUtc)
            .Select(d => new { d.Id, d.RendezVousId })
            .ToListAsync(cancellationToken);

        var echecs = new List<int>();

        foreach (var demande in demandes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var resultat = await TraiterModificationInterneAsync(
                    demande.RendezVousId, demande.Id, null, null, cancellationToken);

                if (resultat is not (StatutTraitementModification.Expiree
                    or StatutTraitementModification.DejaTraitee
                    or StatutTraitementModification.NonExpiree))
                {
                    echecs.Add(demande.Id);
                }
            }
            finally
            {
                _context.ChangeTracker.Clear();
            }
        }

        return echecs;
    }

    private async Task<StatutTraitementModification> TraiterModificationInterneAsync(
        int rendezVousId,
        int modificationId,
        int? utilisateurId,
        bool? accepter,
        CancellationToken cancellationToken)
    {
        var expirationAutomatique = accepter is null;
        if (!expirationAutomatique && utilisateurId is null)
        {
            return StatutTraitementModification.Interdit;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        var bienId = await _context.RendezVous.AsNoTracking()
            .Where(r => r.Id == rendezVousId)
            .Select(r => r.BienId)
            .SingleOrDefaultAsync(cancellationToken);

        if (bienId is null)
        {
            return StatutTraitementModification.Introuvable;
        }

        var biens = await _context.Biens.FromSqlInterpolated(
            $"""
             SELECT * FROM bien
             WHERE id_bien = {bienId.Value}
             FOR UPDATE
             """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var bien = biens.SingleOrDefault();
        if (bien is null)
        {
            return StatutTraitementModification.Introuvable;
        }

        var rendezVous = await _context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleOrDefaultAsync(r => r.Id == rendezVousId && r.BienId == bien.Id,
                cancellationToken);
        var demande = await _context.DemandesModificationRendezVous
            .SingleOrDefaultAsync(d => d.Id == modificationId && d.RendezVousId == rendezVousId,
                cancellationToken);

        if (rendezVous is null || demande is null)
        {
            return StatutTraitementModification.Introuvable;
        }

        if (!expirationAutomatique && (demande.DestinataireId != utilisateurId
            || (utilisateurId != rendezVous.ProposeParId && utilisateurId != bien.AnnonceurId)))
        {
            return StatutTraitementModification.Interdit;
        }

        if (demande.Statut != StatutDemandeModificationRendezVous.EnAttente)
        {
            if (demande.Statut == StatutDemandeModificationRendezVous.Expiree)
            {
                return StatutTraitementModification.Expiree;
            }

            if (!expirationAutomatique &&
                ((accepter == true && demande.Statut == StatutDemandeModificationRendezVous.Acceptee)
                 || (accepter == false && demande.Statut == StatutDemandeModificationRendezVous.Refusee)))
            {
                return StatutTraitementModification.Traitee;
            }

            return StatutTraitementModification.DejaTraitee;
        }

        var maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var expiree = maintenantUtc >= demande.ExpireLeUtc;
        if (expirationAutomatique && !expiree)
        {
            return StatutTraitementModification.NonExpiree;
        }

        var disponibilites = await _context.Disponibilites.FromSqlInterpolated(
            $"""
             SELECT * FROM disponibilite
             WHERE id_bien = {bien.Id}
               AND id_disponibilite IN ({demande.AncienneDisponibiliteId}, {demande.NouvelleDisponibiliteId})
             ORDER BY id_disponibilite
             FOR UPDATE
             """)
            .ToListAsync(cancellationToken);

        var nouvelle = disponibilites.SingleOrDefault(d => d.Id == demande.NouvelleDisponibiliteId);
        if (nouvelle is null)
        {
            return StatutTraitementModification.CreneauIndisponible;
        }

        var statuts = await _context.StatutsDisponibilite
            .Where(s => s.Libelle == StatutsDisponibilite.Libre || s.Libelle == StatutsDisponibilite.Reserve)
            .ToDictionaryAsync(s => s.Libelle, s => s.Id, cancellationToken);
        var libreId = statuts[StatutsDisponibilite.Libre];
        var reserveId = statuts[StatutsDisponibilite.Reserve];

        if (nouvelle.StatutDisponibiliteId != reserveId
            || await CreneauUtiliseParAutreAsync(nouvelle.Id, demande.Id, null, cancellationToken))
        {
            return StatutTraitementModification.CreneauIndisponible;
        }

        var ancienne = disponibilites.SingleOrDefault(d => d.Id == demande.AncienneDisponibiliteId);
        maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        expiree = maintenantUtc >= demande.ExpireLeUtc;
        if (expirationAutomatique && !expiree)
        {
            return StatutTraitementModification.NonExpiree;
        }

        if (!expiree && accepter == true)
        {
            if (!await AutoriseVisitesAsync(bien.Id, cancellationToken))
            {
                return StatutTraitementModification.EtatInvalide;
            }

            if (rendezVous.StatutRendezVous?.Libelle != StatutsRendezVous.Accepte
                || rendezVous.DisponibiliteId != demande.AncienneDisponibiliteId
                || rendezVous.DateHeure != demande.AncienneDateHeureUtc
                || rendezVous.DureeMinutes != demande.AncienneDureeMinutes
                || ancienne is null || ancienne.StatutDisponibiliteId != reserveId
                || ancienne.DureeMinutes != demande.AncienneDureeMinutes
                || HorairesVisite.ConvertirEnUtc(ancienne.Date, ancienne.Heure) != demande.AncienneDateHeureUtc)
            {
                return StatutTraitementModification.EtatInvalide;
            }

            if (nouvelle.DureeMinutes != demande.NouvelleDureeMinutes
                || HorairesVisite.ConvertirEnUtc(nouvelle.Date, nouvelle.Heure) != demande.NouvelleDateHeureUtc
                || await CreneauUtiliseParAutreAsync(ancienne.Id, demande.Id, rendezVous.Id, cancellationToken))
            {
                return StatutTraitementModification.CreneauIndisponible;
            }

            var occupations = await OccupationCreneaux.ChargerAsync(
                _context, bien.Id, cancellationToken,
                rendezVousExcluId: rendezVous.Id, demandeExclueId: demande.Id);
            if (OccupationCreneaux.Chevauche(occupations, demande.NouvelleDateHeureUtc,
                demande.NouvelleDateHeureUtc.AddMinutes(demande.NouvelleDureeMinutes)))
            {
                return StatutTraitementModification.CreneauIndisponible;
            }

            maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
            expiree = maintenantUtc >= demande.ExpireLeUtc;
            if (!expiree)
            {
                rendezVous.DisponibiliteId = nouvelle.Id;
                rendezVous.DateHeure = demande.NouvelleDateHeureUtc;
                rendezVous.DureeMinutes = demande.NouvelleDureeMinutes;
                ancienne.StatutDisponibiliteId = libreId;
                demande.Statut = StatutDemandeModificationRendezVous.Acceptee;
            }
        }

        if (expiree || accepter == false)
        {
            nouvelle.StatutDisponibiliteId = libreId;
            demande.Statut = expiree
                ? StatutDemandeModificationRendezVous.Expiree
                : StatutDemandeModificationRendezVous.Refusee;
        }

        demande.TraiteeLeUtc = maintenantUtc;

        var (sujet, message) = demande.Statut switch
        {
            StatutDemandeModificationRendezVous.Acceptee => (
                "Modification de rendez-vous acceptée",
                $"""
                 Votre proposition de modification a été acceptée.

                 Ancien créneau :
                 {FormaterDateNotification(demande.AncienneDateHeureUtc)}

                 Nouveau créneau confirmé :
                 {FormaterDateNotification(demande.NouvelleDateHeureUtc)}
                 Durée : {demande.NouvelleDureeMinutes} minutes.

                 L'ancien créneau a été libéré.
                 """
            ),

            StatutDemandeModificationRendezVous.Refusee => (
                "Modification de rendez-vous refusée",
                $"""
                 Votre proposition de modification a été refusée.

                 Votre rendez-vous initial reste confirmé :
                 {FormaterDateNotification(demande.AncienneDateHeureUtc)}
                 Durée : {demande.AncienneDureeMinutes} minutes.

                 Vous pouvez proposer un autre créneau si les conditions le permettent,
                 ou annuler votre rendez-vous.
                 """
            ),

            StatutDemandeModificationRendezVous.Expiree => (
                "Proposition de modification expirée",
                $"""
                 Votre proposition a expiré sans acceptation dans le délai prévu.

                 Le nouveau créneau provisoire a été libéré.

                 Votre rendez-vous initial reste confirmé :
                 {FormaterDateNotification(demande.AncienneDateHeureUtc)}
                 Durée : {demande.AncienneDureeMinutes} minutes.
                 """
            ),

            _ => throw new InvalidOperationException(
                "Statut de modification inattendu.")
        };

        AjouterNotificationRendezVous(
            rendezVous.Id,
            demande.InitiateurId,
            bien.Titre,
            sujet,
            message,
            maintenantUtc);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return expiree
            ? StatutTraitementModification.Expiree
            : StatutTraitementModification.Traitee;
    }

    private async Task<bool> CreneauUtiliseParAutreAsync(
        int disponibiliteId,
        int? demandeExclueId,
        int? rendezVousExcluId,
        CancellationToken cancellationToken)
    {
        var rendezVousActif = await _context.RendezVous.AsNoTracking()
            .AnyAsync(r => r.DisponibiliteId == disponibiliteId
                && (rendezVousExcluId == null || r.Id != rendezVousExcluId)
                && r.StatutRendezVous != null
                && (r.StatutRendezVous.Libelle == StatutsRendezVous.Propose
                    || r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte), cancellationToken);

        return rendezVousActif || await _context.DemandesModificationRendezVous.AsNoTracking()
            .AnyAsync(d => (demandeExclueId == null || d.Id != demandeExclueId)
                && d.NouvelleDisponibiliteId == disponibiliteId
                && d.Statut == StatutDemandeModificationRendezVous.EnAttente, cancellationToken);
    }
}
