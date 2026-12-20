using System.Data;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed class GestionDisponibilitesRepository(
    ApplicationDbContext context,
    TimeProvider timeProvider)
    : IGestionDisponibilitesRepository
{
    public async Task<ResultatGestionDisponibilite> ConsulterAsync(
        string identityUserId,
        int bienId,
        DateOnly dateDebut,
        DateOnly dateFin,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken)
            : null;

        var (statut, bien) = await ChargerBienAsync(
            identityUserId,
            bienId,
            cancellationToken);

        if (bien is null)
        {
            return new(statut);
        }

        var creneaux = await context.Disponibilites
            .AsNoTracking()
            .Include(c => c.StatutDisponibilite)
            .Where(c => c.BienId == bienId
                && c.Date >= dateDebut
                && c.Date <= dateFin)
            .OrderBy(c => c.Date)
            .ThenBy(c => c.Heure)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

        var ids = creneaux.Select(c => c.Id).ToArray();

        var rendezVous = await context.RendezVous
            .AsNoTracking()
            .Include(r => r.StatutRendezVous)
            .Include(r => r.ProposePar)
            .Where(r =>
                r.DisponibiliteId.HasValue
                && ids.Contains(r.DisponibiliteId.Value)
                && r.StatutRendezVous != null
                && (
                    r.StatutRendezVous.Libelle
                        == StatutsRendezVous.Propose
                    || r.StatutRendezVous.Libelle
                        == StatutsRendezVous.Accepte
                ))
            .ToListAsync(cancellationToken);

        var demandes = await context.DemandesModificationRendezVous
            .AsNoTracking()
            .Include(d => d.RendezVous)
                .ThenInclude(r => r.ProposePar)
            .Where(d =>
                ids.Contains(d.NouvelleDisponibiliteId)
                && d.Statut
                    == StatutDemandeModificationRendezVous.EnAttente)
            .ToListAsync(cancellationToken);

        var rendezVousParCreneau = rendezVous
            .ToLookup(r => r.DisponibiliteId!.Value);

        var demandesParCreneau = demandes
            .ToLookup(d => d.NouvelleDisponibiliteId);

        var occupations = await OccupationCreneaux.ChargerAsync(
            context,
            bienId,
            cancellationToken);

        var maintenant = timeProvider.GetUtcNow();

        var peutAjouter =
            ReglesGestionDisponibilites.AutoriseAjout(
                bien.StatutPublication,
                bien.EtatVente?.Libelle);

        var resumes = creneaux
            .Where(c =>
                c.StatutDisponibilite?.Libelle
                    != StatutsDisponibilite.Retire
                || rendezVousParCreneau[c.Id].Any()
                || demandesParCreneau[c.Id].Any())
            .Select(c => ConstruireCreneau(
                c,
                bienId,
                rendezVousParCreneau[c.Id].ToArray(),
                demandesParCreneau[c.Id].ToArray(),
                occupations,
                peutAjouter,
                maintenant))
            .ToArray();

        var calendrier = new CalendrierDisponibilitesResume(
            bien.Id,
            bien.Titre,
            bien.Prix,
            bien.Localite,
            bien.CodePostal,
            bien.Rue,
            bien.Numero,
            bien.Images
                .OrderBy(i => i.Ordre)
                .ThenBy(i => i.Id)
                .Select(i => i.Chemin)
                .FirstOrDefault(),
            bien.TypeTransaction?.Libelle,
            bien.NbChambres,
            bien.SurfaceHab,
            bien.PebBien?.Libelle,
            $"{bien.Annonceur.Prenom} {bien.Annonceur.Nom}".Trim(),
            bien.StatutPublication.ToString(),
            EtatsCommerciauxBien.Normaliser(
                bien.EtatVente?.Libelle),
            peutAjouter,
            peutAjouter
                && bien.StatutPublication == StatutAnnonce.Publiee,
            resumes);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(
            StatutGestionDisponibilite.Consulte,
            Calendrier: calendrier);
    }

    public async Task<ResultatGestionDisponibilite> AjouterAsync(
        string identityUserId,
        int bienId,
        DateOnly date,
        TimeOnly heureDebut,
        TimeOnly heureFin,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken)
            : null;

        var (statut, bien) = await ChargerBienAsync(
            identityUserId,
            bienId,
            cancellationToken);

        if (bien is null)
        {
            return new(statut);
        }

        if (!ReglesGestionDisponibilites.AutoriseAjout(
                bien.StatutPublication,
                bien.EtatVente?.Libelle))
        {
            return new(
                StatutGestionDisponibilite.BienIndisponible);
        }

        var validation =
            ReglesGestionDisponibilites.VerifierPlageHoraire(
                date,
                heureDebut,
                heureFin,
                timeProvider.GetUtcNow());

        if (validation.Pl​age is not { } plage)
        {
            return new(validation.Statut);
        }

        var conflit = await VerifierConflitsAsync(
            bien.AnnonceurId,
            plage,
            cancellationToken: cancellationToken);

        if (conflit.Statut
            != StatutGestionDisponibilite.Autorise)
        {
            return conflit;
        }

        var statutLibreId = await context.StatutsDisponibilite
            .AsNoTracking()
            .Where(s => s.Libelle == StatutsDisponibilite.Libre)
            .Select(s => (int?)s.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (statutLibreId is null)
        {
            return new(
                StatutGestionDisponibilite.EtatIncoherent);
        }

        if (plage.DebutUtc
            <= timeProvider.GetUtcNow().UtcDateTime)
        {
            return new(
                StatutGestionDisponibilite.CreneauPasse);
        }

        var creneau = new DisponibiliteEntity
        {
            BienId = bienId,
            Date = plage.Date,
            Heure = plage.HeureDebut,
            DureeMinutes = plage.DureeMinutes,
            StatutDisponibiliteId = statutLibreId.Value
        };

        context.Disponibilites.Add(creneau);

        await context.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(
            StatutGestionDisponibilite.Cree,
            Creneau: new CreneauGestionResume(
                creneau.Id,
                creneau.Date,
                creneau.Heure,
                plage.HeureFin,
                creneau.DureeMinutes,
                EtatCreneauVisite.Libre,
                true,
                true));
    }

    private async Task<(
        StatutGestionDisponibilite Statut,
        BienEntity? Bien)> ChargerBienAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        var utilisateurId = await context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (utilisateurId is null)
        {
            return (
                StatutGestionDisponibilite.UtilisateurIntrouvable,
                null);
        }

        var biensVerrouilles = context.Database.IsRelational()
            ? await context.Biens
                .FromSqlInterpolated(
                    $"""
                     SELECT *
                     FROM bien
                     WHERE id_bien = {bienId}
                     FOR UPDATE
                     """)
                .AsNoTracking()
                .ToListAsync(cancellationToken)
            : await context.Biens
                .AsNoTracking()
                .Where(b => b.Id == bienId)
                .ToListAsync(cancellationToken);

        var bienVerrouille = biensVerrouilles.SingleOrDefault();

        if (bienVerrouille is null)
        {
            return (
                StatutGestionDisponibilite.BienIntrouvable,
                null);
        }

        if (bienVerrouille.AnnonceurId != utilisateurId)
        {
            return (
                StatutGestionDisponibilite.Interdit,
                null);
        }

        if (!ReglesGestionDisponibilites.EstAnnonceEligible(
                bienVerrouille.StatutPublication))
        {
            return (
                StatutGestionDisponibilite.AnnonceNonEligible,
                null);
        }

        var bien = await context.Biens
            .AsNoTracking()
            .Include(b => b.EtatVente)
            .Include(b => b.TypeTransaction)
            .Include(b => b.PebBien)
            .Include(b => b.Annonceur)
            .Include(b => b.Images)
            .SingleAsync(
                b => b.Id == bienId,
                cancellationToken);

        if (bien.EtatVente?.Libelle == "Archivé")
        {
            return (
                StatutGestionDisponibilite.AnnonceNonEligible,
                null);
        }

        return (StatutGestionDisponibilite.Autorise, bien);
    }
    
    public async Task<ResultatGestionDisponibilite> SupprimerAsync(
        string identityUserId,
        int bienId,
        int creneauId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = context.Database.IsRelational()
            ? await context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken)
            : null;

        var (statut, bien) = await ChargerBienAsync(
            identityUserId,
            bienId,
            cancellationToken);

        if (bien is null)
        {
            return new(statut);
        }

        if (!ReglesGestionDisponibilites.AutoriseAjout(
                bien.StatutPublication,
                bien.EtatVente?.Libelle))
        {
            return new(
                StatutGestionDisponibilite.BienIndisponible);
        }

        var (statutCreneau, creneau) =
            await ChargerCreneauLibreAsync(
                bienId,
                creneauId,
                cancellationToken);

        if (creneau is null)
        {
            return new(statutCreneau);
        }

        var statutRetireId = await context.StatutsDisponibilite
            .AsNoTracking()
            .Where(s => s.Libelle == StatutsDisponibilite.Retire)
            .Select(s => (int?)s.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (statutRetireId is null)
        {
            return new(
                StatutGestionDisponibilite.EtatIncoherent);
        }

        var debutUtc = HorairesVisite.ConvertirEnUtc(
            creneau.Date,
            creneau.Heure);

        if (debutUtc is null)
        {
            return new(
                StatutGestionDisponibilite.HoraireLocalInvalide);
        }

        if (debutUtc.Value <= timeProvider.GetUtcNow().UtcDateTime)
        {
            return new(
                StatutGestionDisponibilite.CreneauPasse);
        }

        creneau.StatutDisponibiliteId =
            statutRetireId.Value;

        await context.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(StatutGestionDisponibilite.Supprime);
    }

    private async Task<ResultatGestionDisponibilite>
        VerifierConflitsAsync(
            int annonceurId,
            PlageHoraireVisite plage,
            int? creneauExcluId = null,
            CancellationToken cancellationToken = default)
    {
        var creneaux = await context.Disponibilites
            .AsNoTracking()
            .Where(c =>
                c.Bien != null
                && c.Bien.AnnonceurId == annonceurId
                && c.Date <= plage.Date
                && (
                    creneauExcluId == null
                    || c.Id != creneauExcluId
                )
                && (
                    c.StatutDisponibilite == null
                    || c.StatutDisponibilite.Libelle
                        != StatutsDisponibilite.Retire
                ))
            .Select(c => new
            {
                c.Id,
                c.Date,
                c.Heure,
                c.DureeMinutes,
                Statut = c.StatutDisponibilite != null
                    ? c.StatutDisponibilite.Libelle
                    : null
            })
            .ToListAsync(cancellationToken);

        var conflits = new List<int>();

        foreach (var creneau in creneaux)
        {
            var debutUtc = HorairesVisite.ConvertirEnUtc(
                creneau.Date,
                creneau.Heure);

            if (debutUtc is null)
            {
                if (creneau.Date.DayNumber
                    >= plage.Date.DayNumber - 1)
                {
                    return new(
                        StatutGestionDisponibilite.EtatIncoherent,
                        CreneauxEnConflit: [creneau.Id]);
                }

                continue;
            }

            if (!ReglesGestionDisponibilites.Chevauche(
                    plage,
                    debutUtc.Value,
                    creneau.DureeMinutes))
            {
                continue;
            }

            if (creneau.Statut is not
                (StatutsDisponibilite.Libre
                or StatutsDisponibilite.Reserve)
                || creneau.DureeMinutes <= 0)
            {
                return new(
                    StatutGestionDisponibilite.EtatIncoherent,
                    CreneauxEnConflit: [creneau.Id]);
            }

            conflits.Add(creneau.Id);
        }

        if (conflits.Count > 0)
        {
            return new(
                StatutGestionDisponibilite.Chevauchement,
                CreneauxEnConflit: conflits);
        }

        var occupations =
            await OccupationCreneaux.ChargerPourAnnonceurAsync(
                context,
                annonceurId,
                cancellationToken);

        if (OccupationCreneaux.Chevauche(
                occupations,
                plage.DebutUtc,
                plage.FinUtc))
        {
            return new(
                StatutGestionDisponibilite.Chevauchement);
        }

        return new(StatutGestionDisponibilite.Autorise);
    }
    
    public async Task<ResultatGestionDisponibilite> ModifierAsync(
    string identityUserId,
    int bienId,
    int creneauId,
    DateOnly date,
    TimeOnly heureDebut,
    TimeOnly heureFin,
    CancellationToken cancellationToken = default)
{
    await using var transaction = context.Database.IsRelational()
        ? await context.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken)
        : null;

    var (statut, bien) = await ChargerBienAsync(
        identityUserId,
        bienId,
        cancellationToken);

    if (bien is null)
    {
        return new(statut);
    }

    if (!ReglesGestionDisponibilites.AutoriseAjout(
            bien.StatutPublication,
            bien.EtatVente?.Libelle))
    {
        return new(
            StatutGestionDisponibilite.BienIndisponible);
    }

    var (statutCreneau, ancienCreneau) =
        await ChargerCreneauLibreAsync(
            bienId,
            creneauId,
            cancellationToken);

    if (ancienCreneau is null)
    {
        return new(statutCreneau);
    }

    var validation =
        ReglesGestionDisponibilites.VerifierPlageHoraire(
            date,
            heureDebut,
            heureFin,
            timeProvider.GetUtcNow());

    if (validation.Plage is not { } plage)
    {
        return new(validation.Statut);
    }

    var conflit = await VerifierConflitsAsync(
        bien.AnnonceurId,
        plage,
        creneauExcluId: ancienCreneau.Id,
        cancellationToken: cancellationToken);

    if (conflit.Statut
        != StatutGestionDisponibilite.Autorise)
    {
        return conflit;
    }

    var statutLibreId = ancienCreneau.StatutDisponibiliteId;

    var statutRetireId = await context.StatutsDisponibilite
        .AsNoTracking()
        .Where(s => s.Libelle == StatutsDisponibilite.Retire)
        .Select(s => (int?)s.Id)
        .SingleOrDefaultAsync(cancellationToken);

    if (statutLibreId is null || statutRetireId is null)
    {
        return new(
            StatutGestionDisponibilite.EtatIncoherent);
    }

    var maintenant = timeProvider.GetUtcNow();

    var ancienDebutUtc = HorairesVisite.ConvertirEnUtc(
        ancienCreneau.Date,
        ancienCreneau.Heure);

    if (ancienDebutUtc is null)
    {
        return new(
            StatutGestionDisponibilite.HoraireLocalInvalide);
    }

    if (ancienDebutUtc.Value <= maintenant.UtcDateTime
        || plage.DebutUtc <= maintenant.UtcDateTime)
    {
        return new(
            StatutGestionDisponibilite.CreneauPasse);
    }

    var horairesIdentiques =
        ancienCreneau.Date == plage.Date
        && ancienCreneau.Heure == plage.HeureDebut
        && ancienCreneau.DureeMinutes == plage.DureeMinutes;

    if (horairesIdentiques)
    {
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new(
            StatutGestionDisponibilite.Modifie,
            Creneau: new CreneauGestionResume(
                ancienCreneau.Id,
                ancienCreneau.Date,
                ancienCreneau.Heure,
                plage.HeureFin,
                ancienCreneau.DureeMinutes,
                EtatCreneauVisite.Libre,
                true,
                true));
    }

    ancienCreneau.StatutDisponibiliteId =
        statutRetireId.Value;

    var nouveauCreneau = new DisponibiliteEntity
    {
        BienId = bienId,
        Date = plage.Date,
        Heure = plage.HeureDebut,
        DureeMinutes = plage.DureeMinutes,
        StatutDisponibiliteId = statutLibreId.Value
    };

    context.Disponibilites.Add(nouveauCreneau);

    await context.SaveChangesAsync(cancellationToken);

    if (transaction is not null)
    {
        await transaction.CommitAsync(cancellationToken);
    }

    return new(
        StatutGestionDisponibilite.Modifie,
        Creneau: new CreneauGestionResume(
            nouveauCreneau.Id,
            nouveauCreneau.Date,
            nouveauCreneau.Heure,
            plage.HeureFin,
            nouveauCreneau.DureeMinutes,
            EtatCreneauVisite.Libre,
            true,
            true));
}

    private static CreneauGestionResume ConstruireCreneau(
        DisponibiliteEntity creneau,
        int bienId,
        IReadOnlyList<RendezVousEntity> rendezVous,
        IReadOnlyList<DemandeModificationRendezVousEntity> demandes,
        IReadOnlyList<OccupationCreneaux.Occupation> occupations,
        bool peutGerer,
        DateTimeOffset maintenant)
    {
        var statut = creneau.StatutDisponibilite?.Libelle;

        var debutUtc = HorairesVisite.ConvertirEnUtc(
            creneau.Date,
            creneau.Heure);

        var heureFin = CalculerHeureFin(creneau);

        var finUtc = heureFin.HasValue
            ? HorairesVisite.ConvertirEnUtc(
                creneau.Date,
                heureFin.Value)
            : null;

        var etat = EtatCreneauVisite.Incoherent;

        RendezVousEntity? visite = null;

        if (debutUtc.HasValue
            && finUtc.HasValue
            && (finUtc.Value - debutUtc.Value).TotalMinutes
                == creneau.DureeMinutes)
        {
            if (statut == StatutsDisponibilite.Libre
                && rendezVous.Count == 0
                && demandes.Count == 0
                && !OccupationCreneaux.Chevauche(
                    occupations,
                    debutUtc.Value,
                    finUtc.Value))
            {
                etat = EtatCreneauVisite.Libre;
            }
            else if (statut == StatutsDisponibilite.Reserve
                && rendezVous.Count == 1
                && demandes.Count == 0
                && rendezVous[0].BienId == bienId
                && rendezVous[0].DateHeure == debutUtc.Value
                && rendezVous[0].DureeMinutes
                    == creneau.DureeMinutes)
            {
                visite = rendezVous[0];

                etat = visite.StatutRendezVous?.Libelle
                    == StatutsRendezVous.Accepte
                    ? EtatCreneauVisite.Confirme
                    : EtatCreneauVisite.ReserveProvisoirement;
            }
            else if (statut == StatutsDisponibilite.Reserve
                && rendezVous.Count == 0
                && demandes.Count == 1
                && demandes[0].RendezVous.BienId == bienId
                && demandes[0].NouvelleDateHeureUtc
                    == debutUtc.Value
                && demandes[0].NouvelleDureeMinutes
                    == creneau.DureeMinutes)
            {
                visite = demandes[0].RendezVous;

                etat =
                    EtatCreneauVisite.ReserveProvisoirement;
            }
            else if (statut == StatutsDisponibilite.Retire
                && rendezVous.Count == 0
                && demandes.Count == 0)
            {
                etat = EtatCreneauVisite.Retire;
            }
        }

        var modifiable = peutGerer
            && etat == EtatCreneauVisite.Libre
            && debutUtc.HasValue
            && debutUtc.Value > maintenant.UtcDateTime;

        return new CreneauGestionResume(
            creneau.Id,
            creneau.Date,
            creneau.Heure,
            heureFin,
            creneau.DureeMinutes,
            etat,
            modifiable,
            modifiable,
            visite?.Id,
            visite?.ProposePar is { } client
                ? $"{client.Prenom} {client.Nom}".Trim()
                : null,
            visite?.ProposePar?.Telephone);
    }

    private static TimeOnly? CalculerHeureFin(
        DisponibiliteEntity creneau)
    {
        if (creneau.DureeMinutes <= 0)
        {
            return null;
        }

        var ticks = creneau.Heure.Ticks
            + (long)creneau.DureeMinutes
                * TimeSpan.TicksPerMinute;

        return ticks < TimeSpan.TicksPerDay
            ? new TimeOnly(ticks)
            : null;
    }
    
    private async Task<(
    StatutGestionDisponibilite Statut,
    DisponibiliteEntity? Creneau)> ChargerCreneauLibreAsync(
    int bienId,
    int creneauId,
    CancellationToken cancellationToken)
{
    var creneaux = context.Database.IsRelational()
        ? await context.Disponibilites
            .FromSqlInterpolated(
                $"""
                 SELECT *
                 FROM disponibilite
                 WHERE id_disponibilite = {creneauId}
                   AND id_bien = {bienId}
                 FOR UPDATE
                 """)
            .ToListAsync(cancellationToken)
        : await context.Disponibilites
            .Where(c => c.Id == creneauId && c.BienId == bienId)
            .ToListAsync(cancellationToken);

    var creneau = creneaux.SingleOrDefault();

    if (creneau is null)
    {
        return (
            StatutGestionDisponibilite.CreneauIntrouvable,
            null);
    }

    var libelleStatut = await context.StatutsDisponibilite
        .AsNoTracking()
        .Where(s => s.Id == creneau.StatutDisponibiliteId)
        .Select(s => s.Libelle)
        .SingleOrDefaultAsync(cancellationToken);

    var verification =
        ReglesGestionDisponibilites.VerifierModification(
            libelleStatut,
            creneau.Date,
            creneau.Heure,
            timeProvider.GetUtcNow());

    if (verification
        != StatutGestionDisponibilite.Autorise)
    {
        return (verification, null);
    }

    var rendezVousActif = await context.RendezVous
        .AsNoTracking()
        .AnyAsync(r =>
            r.DisponibiliteId == creneauId
            && r.StatutRendezVous != null
            && (
                r.StatutRendezVous.Libelle
                    == StatutsRendezVous.Propose
                || r.StatutRendezVous.Libelle
                    == StatutsRendezVous.Accepte
            ),
            cancellationToken);

    if (rendezVousActif)
    {
        return (
            StatutGestionDisponibilite.CreneauNonLibre,
            null);
    }

    var modificationEnAttente =
        await context.DemandesModificationRendezVous
            .AsNoTracking()
            .AnyAsync(d =>
                (
                    d.AncienneDisponibiliteId == creneauId
                    || d.NouvelleDisponibiliteId == creneauId
                )
                && d.Statut
                    == StatutDemandeModificationRendezVous.EnAttente,
                cancellationToken);

    if (modificationEnAttente)
    {
        return (
            StatutGestionDisponibilite.CreneauNonLibre,
            null);
    }

    var debutUtc = HorairesVisite.ConvertirEnUtc(
        creneau.Date,
        creneau.Heure);

    var heureFin = CalculerHeureFin(creneau);

    if (debutUtc is null || heureFin is null)
    {
        return (
            StatutGestionDisponibilite.EtatIncoherent,
            null);
    }

    var finUtc = HorairesVisite.ConvertirEnUtc(
        creneau.Date,
        heureFin.Value);

    if (finUtc is null
        || (finUtc.Value - debutUtc.Value).TotalMinutes
            != creneau.DureeMinutes)
    {
        return (
            StatutGestionDisponibilite.EtatIncoherent,
            null);
    }

    var occupations = await OccupationCreneaux.ChargerAsync(
        context,
        bienId,
        cancellationToken);

    if (OccupationCreneaux.Chevauche(
            occupations,
            debutUtc.Value,
            finUtc.Value))
    {
        return (
            StatutGestionDisponibilite.CreneauNonLibre,
            null);
    }

    return (
        StatutGestionDisponibilite.Autorise,
        creneau);
}
}