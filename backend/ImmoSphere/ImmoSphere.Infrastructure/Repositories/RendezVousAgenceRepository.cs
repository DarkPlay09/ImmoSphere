using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Demandes de visite et rendez-vous d'une agence (UC26, US 26.4 et 26.5) : ceux dont l'annonceur
/// du bien est un agent de l'agence (<see cref="AgentsAgenceQuery"/>). Filtres, tri, comptages et
/// pagination sont exécutés côté base ; lecture sans suivi et projetée.
/// </summary>
public sealed class RendezVousAgenceRepository : IRendezVousAgenceRepository
{
    private readonly ApplicationDbContext _db;

    public RendezVousAgenceRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<bool> IsAgentOfAgenceAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
        AgentsAgenceQuery.Agents(_db, agenceId).AnyAsync(u => u.Id == agentId, cancellationToken);

    public Task<bool> IsBienOfAgenceAsync(int agenceId, int bienId, CancellationToken cancellationToken)
    {
        var agents = AgentsAgenceQuery.Agents(_db, agenceId).Select(u => u.Id);
        return _db.Biens.AsNoTracking().AnyAsync(b => b.Id == bienId && agents.Contains(b.AnnonceurId), cancellationToken);
    }

    public async Task<PageRendezVousAgence> ListRendezVousAsync(
        ContexteRendezVousAgence contexte,
        RechercheRendezVousAgence recherche,
        CancellationToken cancellationToken)
    {
        var baseAgence = RendezVousDeLAgence(contexte.AgenceId, contexte.AgentId);
        var sansStatut = FiltrerSansStatut(baseAgence, recherche, contexte.Bornes);
        var filtres = FiltrerStatut(sansStatut, recherche.Statut, contexte.Bornes.MaintenantUtc);

        int total = await filtres.CountAsync(cancellationToken);
        var lignes = await Projeter(Trier(filtres, recherche.Statut), contexte.IdentityUserId)
            .Skip((recherche.Page - 1) * recherche.TaillePage)
            .Take(recherche.TaillePage)
            .ToListAsync(cancellationToken);

        return new PageRendezVousAgence(
            lignes.Select(VersDomaine).ToList(),
            total,
            recherche.Page,
            recherche.TaillePage,
            await CompterParStatutAsync(sansStatut, contexte.Bornes, cancellationToken),
            await ListerBiensAsync(baseAgence, cancellationToken));
    }

    public Task<int> CompterModificationsEnAttenteAsync(
        int agenceId,
        DateTime maintenantUtc,
        CancellationToken cancellationToken,
        int? agentId = null) =>
        RendezVousDeLAgence(agenceId, agentId)
            .SelectMany(r => r.DemandesModification, (r, d) => new { AgentId = r.Bien!.AnnonceurId, Demande = d })
            .CountAsync(x =>
                x.Demande.Statut == StatutDemandeModificationRendezVous.EnAttente
                && x.Demande.ExpireLeUtc > maintenantUtc
                && x.Demande.DestinataireId == x.AgentId,
                cancellationToken);

    private IQueryable<RendezVousEntity> RendezVousDeLAgence(int agenceId, int? agentId = null)
    {
        var agents = AgentsAgenceQuery.Agents(_db, agenceId).Select(u => u.Id);
        var requete = _db.RendezVous
            .AsNoTracking()
            .Where(r => r.Bien != null && agents.Contains(r.Bien.AnnonceurId));
        return agentId is int id ? requete.Where(r => r.Bien!.AnnonceurId == id) : requete;
    }

    private static IQueryable<RendezVousEntity> FiltrerSansStatut(
        IQueryable<RendezVousEntity> requete,
        RechercheRendezVousAgence recherche,
        BornesTemporellesRendezVous bornes)
    {
        if (recherche.Texte is { } texte)
        {
            string motif = texte.ToLower();
            requete = requete.Where(r =>
                (r.Bien != null && r.Bien.Titre != null && r.Bien.Titre.ToLower().Contains(motif))
                || (r.Bien != null && r.Bien.Localite != null && r.Bien.Localite.ToLower().Contains(motif))
                || (r.Bien != null && r.Bien.CodePostal != null && r.Bien.CodePostal.Contains(motif))
                || (r.Bien != null && r.Bien.EstAdresseConfidentielle == false && r.Bien.Rue != null && r.Bien.Rue.ToLower().Contains(motif))
                || (r.ProposePar != null && r.ProposePar.Prenom.ToLower().Contains(motif))
                || (r.ProposePar != null && r.ProposePar.Nom.ToLower().Contains(motif)));
        }

        if (recherche.AgentId is int agentId)
        {
            requete = requete.Where(r => r.Bien != null && r.Bien.AnnonceurId == agentId);
        }

        if (recherche.BienId is int bienId)
        {
            requete = requete.Where(r => r.BienId == bienId);
        }

        if (bornes.DebutPeriodeUtc is DateTime debut && bornes.FinPeriodeUtc is DateTime fin)
        {
            requete = requete.Where(r => r.DateHeure >= debut && r.DateHeure < fin);
        }

        return requete;
    }

    private static IQueryable<RendezVousEntity> FiltrerStatut(
        IQueryable<RendezVousEntity> requete,
        StatutFiltreRendezVous? statut,
        DateTime maintenantUtc) => statut switch
    {
        StatutFiltreRendezVous.ATraiter => requete.Where(r =>
            r.StatutRendezVous != null
            && r.StatutRendezVous.Libelle == StatutsRendezVous.Propose
            && r.DateHeure > maintenantUtc),
        StatutFiltreRendezVous.AVenir => requete.Where(r =>
            r.StatutRendezVous != null
            && r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte
            && r.DateHeure > maintenantUtc),
        StatutFiltreRendezVous.Passes => requete.Where(r =>
            r.DateHeure <= maintenantUtc
            && (r.StatutRendezVous == null
                || (r.StatutRendezVous.Libelle != StatutsRendezVous.Annule
                    && r.StatutRendezVous.Libelle != StatutsRendezVous.Refuse))),
        StatutFiltreRendezVous.Annules => requete.Where(r =>
            r.StatutRendezVous != null && r.StatutRendezVous.Libelle == StatutsRendezVous.Annule),
        StatutFiltreRendezVous.Refuses => requete.Where(r =>
            r.StatutRendezVous != null && r.StatutRendezVous.Libelle == StatutsRendezVous.Refuse),
        _ => requete,
    };

    private static IQueryable<RendezVousEntity> Trier(
        IQueryable<RendezVousEntity> requete,
        StatutFiltreRendezVous? statut) => statut is StatutFiltreRendezVous.ATraiter or StatutFiltreRendezVous.AVenir
        ? requete.OrderBy(r => r.DateHeure).ThenBy(r => r.Id)
        : requete.OrderByDescending(r => r.DateHeure).ThenByDescending(r => r.Id);

    private static IQueryable<LigneRendezVous> Projeter(IQueryable<RendezVousEntity> requete, string identityUserId) =>
        requete.Select(r => new LigneRendezVous
        {
            Id = r.Id,
            DateHeureUtc = r.DateHeure,
            DureeMinutes = r.DureeMinutes,
            Statut = r.StatutRendezVous != null ? r.StatutRendezVous.Libelle : string.Empty,
            ModificationEnAttente = r.DemandesModification.Any(d =>
                d.Statut == StatutDemandeModificationRendezVous.EnAttente),
            EstAnnonceDuGestionnaire = r.Bien != null && r.Bien.Annonceur.IdentityUserId == identityUserId,
            BienId = r.BienId ?? 0,
            TitreBien = r.Bien != null ? r.Bien.Titre : null,
            ImagePrincipale = r.Bien != null
                ? r.Bien.Images.OrderBy(i => i.Ordre).ThenBy(i => i.Id).Select(i => i.Chemin).FirstOrDefault()
                : null,
            // Même règle que RendezVousRepository : rue et numéro masqués sauf EstAdresseConfidentielle == false.
            Rue = r.Bien != null && r.Bien.EstAdresseConfidentielle == false ? r.Bien.Rue : null,
            Numero = r.Bien != null && r.Bien.EstAdresseConfidentielle == false ? r.Bien.Numero : null,
            CodePostal = r.Bien != null ? r.Bien.CodePostal : null,
            Localite = r.Bien != null ? r.Bien.Localite : null,
            Prix = r.Bien != null ? r.Bien.Prix : null,
            SurfaceHabitable = r.Bien != null ? r.Bien.SurfaceHab : null,
            Peb = r.Bien != null && r.Bien.PebBien != null ? r.Bien.PebBien.Libelle : null,
            ConsommationEnergie = r.Bien != null ? r.Bien.ConsEnergie : null,
            TypeTransaction = r.Bien != null ? r.Bien.TypeTransaction.Libelle : string.Empty,
            ClientPrenom = r.ProposePar != null ? r.ProposePar.Prenom : string.Empty,
            ClientNom = r.ProposePar != null ? r.ProposePar.Nom : string.Empty,
            ClientTelephone = r.ProposePar != null ? r.ProposePar.Telephone : null,
            ClientEmail = r.ProposePar != null ? r.ProposePar.IdentityUser.Email : null,
            AgentId = r.Bien != null ? r.Bien.AnnonceurId : 0,
            AgentPrenom = r.Bien != null ? r.Bien.Annonceur.Prenom : string.Empty,
            AgentNom = r.Bien != null ? r.Bien.Annonceur.Nom : string.Empty,
            AgentPhoto = r.Bien != null ? r.Bien.Annonceur.PhotoProfil : null,
        });

    private static RendezVousAgence VersDomaine(LigneRendezVous ligne) => new(
        ligne.Id,
        ligne.DateHeureUtc,
        ligne.DureeMinutes,
        ligne.Statut,
        ligne.ModificationEnAttente,
        ligne.EstAnnonceDuGestionnaire,
        new BienRendezVousAgence(
            ligne.BienId,
            ligne.TitreBien ?? string.Empty,
            ligne.ImagePrincipale,
            ligne.Rue,
            ligne.Numero,
            ligne.CodePostal,
            ligne.Localite,
            ligne.Prix,
            ligne.SurfaceHabitable,
            ClassePerformanceEnergetique.Calculer(
                null,
                ligne.ConsommationEnergie is decimal consommation ? (double)consommation : null,
                ligne.Peb,
                ligne.CodePostal),
            ligne.TypeTransaction),
        new ClientRendezVousAgence(
            ligne.ClientPrenom,
            ligne.ClientNom,
            ligne.ClientTelephone,
            ligne.ClientEmail),
        new AgentRendezVousAgence(
            ligne.AgentId,
            ligne.AgentPrenom,
            ligne.AgentNom,
            ligne.AgentPhoto));

    private static async Task<CompteursRendezVousAgence> CompterParStatutAsync(
        IQueryable<RendezVousEntity> requete,
        BornesTemporellesRendezVous bornes,
        CancellationToken cancellationToken)
    {
        var maintenantUtc = bornes.MaintenantUtc;
        var finSemaineUtc = bornes.FinSemaineUtc;

        var compteurs = await requete
            .Select(r => new
            {
                Statut = r.StatutRendezVous != null ? r.StatutRendezVous.Libelle : null,
                r.DateHeure,
            })
            .GroupBy(_ => 1)
            .Select(g => new CompteursRendezVousAgence(
                g.Count(x => x.Statut == StatutsRendezVous.Propose && x.DateHeure > maintenantUtc),
                g.Count(x => x.Statut == StatutsRendezVous.Accepte && x.DateHeure > maintenantUtc),
                g.Count(x => x.DateHeure <= maintenantUtc
                    && x.Statut != StatutsRendezVous.Annule
                    && x.Statut != StatutsRendezVous.Refuse),
                g.Count(x => x.Statut == StatutsRendezVous.Annule),
                g.Count(x => x.Statut == StatutsRendezVous.Refuse),
                g.Count(x => x.Statut == StatutsRendezVous.Accepte
                    && x.DateHeure > maintenantUtc
                    && x.DateHeure < finSemaineUtc)))
            .FirstOrDefaultAsync(cancellationToken);

        return compteurs ?? CompteursRendezVousAgence.Aucun;
    }

    private static async Task<IReadOnlyList<OptionBienRendezVousAgence>> ListerBiensAsync(
        IQueryable<RendezVousEntity> requete,
        CancellationToken cancellationToken)
    {
        var biens = await requete
            .Where(r => r.Bien != null)
            .Select(r => new { Id = r.Bien!.Id, Titre = r.Bien.Titre ?? string.Empty })
            .Distinct()
            .OrderBy(b => b.Titre)
            .ThenBy(b => b.Id)
            .ToListAsync(cancellationToken);

        return biens.Select(b => new OptionBienRendezVousAgence(b.Id, b.Titre)).ToList();
    }

    /// <summary>Colonnes projetées en base pour une ligne de rendez-vous.</summary>
    private sealed class LigneRendezVous
    {
        public int Id { get; init; }
        public DateTime DateHeureUtc { get; init; }
        public int? DureeMinutes { get; init; }
        public string Statut { get; init; } = string.Empty;
        public bool ModificationEnAttente { get; init; }
        public bool EstAnnonceDuGestionnaire { get; init; }
        public int BienId { get; init; }
        public string? TitreBien { get; init; }
        public string? ImagePrincipale { get; init; }
        public string? Rue { get; init; }
        public string? Numero { get; init; }
        public string? CodePostal { get; init; }
        public string? Localite { get; init; }
        public decimal? Prix { get; init; }
        public decimal? SurfaceHabitable { get; init; }
        public string? Peb { get; init; }
        public decimal? ConsommationEnergie { get; init; }
        public string TypeTransaction { get; init; } = string.Empty;
        public string ClientPrenom { get; init; } = string.Empty;
        public string ClientNom { get; init; } = string.Empty;
        public string? ClientTelephone { get; init; }
        public string? ClientEmail { get; init; }
        public int AgentId { get; init; }
        public string AgentPrenom { get; init; } = string.Empty;
        public string AgentNom { get; init; } = string.Empty;
        public string? AgentPhoto { get; init; }
    }
}
