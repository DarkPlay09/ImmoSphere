using System.Data;
using ImmoSphere.Domain.Core.Bien;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class RendezVousRepository
{
    public async Task<StatutAnnulationRendezVous> AnnulerAsync(
        string identityUserId,
        int rendezVousId,
        string? motif,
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
            return StatutAnnulationRendezVous.DemandeurIntrouvable;
        }

        var bienId = await _context.RendezVous
            .AsNoTracking()
            .Where(r => r.Id == rendezVousId)
            .Select(r => r.BienId)
            .SingleOrDefaultAsync(cancellationToken);

        if (bienId is null)
        {
            return StatutAnnulationRendezVous.Introuvable;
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
            return StatutAnnulationRendezVous.Introuvable;
        }

        var rendezVous = await _context.RendezVous
            .Include(r => r.StatutRendezVous)
            .SingleOrDefaultAsync(
                r => r.Id == rendezVousId
                    && r.BienId == bien.Id,
                cancellationToken);

        if (rendezVous is null)
        {
            return StatutAnnulationRendezVous.Introuvable;
        }

        if (utilisateurId != rendezVous.ProposeParId
            && utilisateurId != bien.PublieParId)
        {
            return StatutAnnulationRendezVous.Interdit;
        }

        var statut = rendezVous.StatutRendezVous?.Libelle;

        if (statut == StatutsRendezVous.Annule)
        {
            return StatutAnnulationRendezVous.Annule;
        }

        if (statut != StatutsRendezVous.Propose
            && statut != StatutsRendezVous.Accepte)
        {
            return StatutAnnulationRendezVous.EtatInvalide;
        }

        var maintenantUtc =
            _timeProvider.GetUtcNow().UtcDateTime;

        if (rendezVous.DateHeure <= maintenantUtc)
        {
            return StatutAnnulationRendezVous.DelaiDepasse;
        }

        if (rendezVous.DisponibiliteId is not int disponibiliteId)
        {
            return StatutAnnulationRendezVous.EtatInvalide;
        }

        var demandeEnCours =
            await _context.DemandesModificationRendezVous
                .SingleOrDefaultAsync(
                    d => d.RendezVousId == rendezVous.Id
                        && d.Statut ==
                            StatutDemandeModificationRendezVous.EnAttente,
                    cancellationToken);

        if (demandeEnCours is not null
            && (demandeEnCours.AncienneDisponibiliteId != disponibiliteId
                || demandeEnCours.AncienneDateHeureUtc != rendezVous.DateHeure
                || demandeEnCours.AncienneDureeMinutes != rendezVous.DureeMinutes))
        {
            return StatutAnnulationRendezVous.EtatInvalide;
        }

        var nouvelleDisponibiliteId =
            demandeEnCours?.NouvelleDisponibiliteId
            ?? disponibiliteId;

        var disponibilites = await _context.Disponibilites
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM disponibilite
                 WHERE id_bien = {bien.Id}
                   AND id_disponibilite IN (
                       {disponibiliteId},
                       {nouvelleDisponibiliteId}
                   )
                 ORDER BY id_disponibilite
                 FOR UPDATE
                 """)
            .ToListAsync(cancellationToken);

        var disponibiliteInitiale = disponibilites
            .SingleOrDefault(d => d.Id == disponibiliteId);

        if (disponibiliteInitiale is null)
        {
            return StatutAnnulationRendezVous.CreneauIndisponible;
        }

        var statutsDisponibilite =
            await _context.StatutsDisponibilite
                .Where(s =>
                    s.Libelle == StatutsDisponibilite.Libre
                    || s.Libelle == StatutsDisponibilite.Reserve)
                .ToDictionaryAsync(
                    s => s.Libelle,
                    s => s.Id,
                    cancellationToken);

        var statutLibreId =
            statutsDisponibilite[StatutsDisponibilite.Libre];

        var statutReserveId =
            statutsDisponibilite[StatutsDisponibilite.Reserve];

        if (disponibiliteInitiale.StatutDisponibiliteId
            != statutReserveId)
        {
            return StatutAnnulationRendezVous.CreneauIndisponible;
        }

        if (await CreneauUtiliseParAutreAsync(
                disponibiliteInitiale.Id,
                demandeEnCours?.Id,
                rendezVous.Id,
                cancellationToken))
        {
            return StatutAnnulationRendezVous.CreneauIndisponible;
        }

        var disponibiliteProvisoire = demandeEnCours is null
            ? null
            : disponibilites.SingleOrDefault(
                d => d.Id == demandeEnCours.NouvelleDisponibiliteId);

        if (demandeEnCours is not null)
        {
            if (disponibiliteProvisoire is null
                || disponibiliteProvisoire.Id == disponibiliteInitiale.Id
                || disponibiliteProvisoire.StatutDisponibiliteId
                    != statutReserveId)
            {
                return StatutAnnulationRendezVous.CreneauIndisponible;
            }

            if (await CreneauUtiliseParAutreAsync(
                    disponibiliteProvisoire.Id,
                    demandeEnCours.Id,
                    null,
                    cancellationToken))
            {
                return StatutAnnulationRendezVous.CreneauIndisponible;
            }
        }

        var statutAnnuleId = await _context.StatutsRendezVous
            .Where(s => s.Libelle == StatutsRendezVous.Annule)
            .Select(s => s.Id)
            .SingleAsync(cancellationToken);

        maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;

        if (rendezVous.DateHeure <= maintenantUtc)
        {
            return StatutAnnulationRendezVous.DelaiDepasse;
        }

        disponibiliteInitiale.StatutDisponibiliteId =
            statutLibreId;

        if (demandeEnCours is not null
            && disponibiliteProvisoire is not null)
        {
            disponibiliteProvisoire.StatutDisponibiliteId =
                statutLibreId;

            demandeEnCours.Statut =
                StatutDemandeModificationRendezVous.Annulee;

            demandeEnCours.TraiteeLeUtc = maintenantUtc;
        }

        rendezVous.StatutRendezVousId = statutAnnuleId;
        rendezVous.AnnuleLeUtc = maintenantUtc;
        rendezVous.AnnuleParId = utilisateurId.Value;
        rendezVous.MotifAnnulation = motif;

        var destinataireAnnulationId =
            utilisateurId == rendezVous.ProposeParId
                ? bien.PublieParId
                : rendezVous.ProposeParId;

        var messageAnnulation = $"""
                                 L'autre participant a annulé votre rendez-vous.

                                 Visite concernée :
                                 {FormaterDateNotification(rendezVous.DateHeure)}

                                 Le rendez-vous est désormais annulé.
                                 Vous ne devez plus vous présenter à cette visite.
                                 """;

        if (!string.IsNullOrWhiteSpace(motif))
        {
            messageAnnulation += $"\n\nMotif de l'annulation :\n{motif}";
        }

        if (demandeEnCours is not null)
        {
            messageAnnulation +=
                "\n\nLa proposition de modification en cours a également été annulée.";
        }

        AjouterNotificationRendezVous(
            rendezVous.Id,
            destinataireAnnulationId,
            bien.Titre,
            "Rendez-vous annulé",
            messageAnnulation,
            maintenantUtc);

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return StatutAnnulationRendezVous.Annule;
    }
}