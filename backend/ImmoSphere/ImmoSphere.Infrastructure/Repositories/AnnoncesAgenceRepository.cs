using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Annonces d'une agence (UC26, US 26.3) : les biens dont l'annonceur est un agent de l'agence
/// (<see cref="AgentsAgenceQuery"/>, même définition que la page Équipe). Filtres, tri, comptages
/// et pagination sont faits par la base ; lecture sans suivi, projetée.
/// </summary>
public sealed partial class AnnoncesAgenceRepository : IAnnoncesAgenceRepository
{
    private readonly ApplicationDbContext _db;

    public AnnoncesAgenceRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<bool> IsAgentOfAgenceAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
        AgentsAgenceQuery.Agents(_db, agenceId).AnyAsync(u => u.Id == agentId, cancellationToken);

    public async Task<PageAnnoncesAgence> ListAnnoncesAsync(
        ContexteAnnoncesAgence contexte,
        RechercheAnnoncesAgence recherche,
        CancellationToken cancellationToken)
    {
        var annoncesAgence = AnnoncesDeLAgence(contexte.AgenceId, contexte.AgentId);
        var sansStatut = FiltrerSansStatut(annoncesAgence, recherche);
        var filtrees = FiltrerStatut(sansStatut, recherche.Statut);

        int total = await filtrees.CountAsync(cancellationToken);
        var annonces = await Projeter(Trier(filtrees, recherche.Tri), contexte.IdentityUserId)
            .Skip((recherche.Page - 1) * recherche.TaillePage)
            .Take(recherche.TaillePage)
            .ToListAsync(cancellationToken);

        return new PageAnnoncesAgence(
            annonces.Select(VersAnnonce).ToList(),
            total,
            recherche.Page,
            recherche.TaillePage,
            await CompterParStatutAsync(sansStatut, cancellationToken),
            await CalculerIndicateursAsync(annoncesAgence, contexte.DebutTrimestreUtc, cancellationToken));
    }

    private IQueryable<BienEntity> AnnoncesDeLAgence(int agenceId, int? agentId = null)
    {
        var agents = AgentsAgenceQuery.Agents(_db, agenceId).Select(u => u.Id);
        var biens = _db.Biens.AsNoTracking().Where(b => agents.Contains(b.AnnonceurId));
        return agentId is int id ? biens.Where(b => b.AnnonceurId == id) : biens;
    }

    private static IQueryable<BienEntity> FiltrerSansStatut(IQueryable<BienEntity> biens, RechercheAnnoncesAgence recherche)
    {
        if (recherche.Texte is { } texte)
        {
            // Comparaison en minuscules, traduite en SQL (lower(...) LIKE ...) : aucune évaluation côté client.
            string motif = texte.ToLower();
            biens = biens.Where(b =>
                (b.Titre != null && b.Titre.ToLower().Contains(motif))
                || (b.Localite != null && b.Localite.ToLower().Contains(motif))
                || (b.CodePostal != null && b.CodePostal.Contains(motif))
                || (b.EstAdresseConfidentielle != true && b.Rue != null && b.Rue.ToLower().Contains(motif)));
        }

        if (recherche.AgentId is int agentId)
        {
            biens = biens.Where(b => b.AnnonceurId == agentId);
        }

        if (recherche.TypeTransactionId is int typeTransactionId)
        {
            biens = biens.Where(b => b.TypeTransactionId == typeTransactionId);
        }

        if (recherche.TypeBienId is int typeBienId)
        {
            biens = biens.Where(b => b.TypeBienId == typeBienId);
        }

        return biens;
    }

    private static IQueryable<BienEntity> FiltrerStatut(IQueryable<BienEntity> biens, StatutFiltreAnnonce? statut) => statut switch
    {
        StatutFiltreAnnonce.Publiee => biens.Where(b => b.StatutPublication == StatutAnnonce.Publiee),
        StatutFiltreAnnonce.Brouillon => biens.Where(b => b.StatutPublication == StatutAnnonce.Brouillon),
        StatutFiltreAnnonce.Retiree => biens.Where(b =>
            b.StatutPublication == StatutAnnonce.Retiree || b.StatutPublication == StatutAnnonce.RetireeParModeration),
        StatutFiltreAnnonce.Archivee => biens.Where(b =>
            b.EtatVente != null && b.EtatVente.Libelle == ReferentielAnnoncesAgence.EtatVenteArchive),
        _ => biens,
    };

    private static IQueryable<BienEntity> Trier(IQueryable<BienEntity> biens, TriAnnoncesAgence tri) => tri switch
    {
        // Un prix de vente et un loyer mensuel ne se comparent pas (I5) : ventes d'abord, puis locations, chacune
        // triée par prix. Les biens sans prix (brouillons incomplets) restent en fin de liste.
        TriAnnoncesAgence.PrixCroissant => ParTypeDeTransaction(biens).ThenBy(b => b.Prix).ThenByDescending(b => b.Id),
        TriAnnoncesAgence.PrixDecroissant => ParTypeDeTransaction(biens).ThenByDescending(b => b.Prix).ThenByDescending(b => b.Id),
        // L'identifiant suit l'ordre de création ; la date de publication est vide pour les brouillons.
        _ => biens.OrderByDescending(b => b.Id),
    };

    private static IOrderedQueryable<BienEntity> ParTypeDeTransaction(IQueryable<BienEntity> biens) =>
        biens
            .OrderBy(b => b.Prix == null)
            .ThenBy(b => b.TypeTransaction.Libelle == TypesTransactionBien.Vente ? 0
                : b.TypeTransaction.Libelle == TypesTransactionBien.Location ? 1
                : 2);

    private static IQueryable<LigneAnnonce> Projeter(IQueryable<BienEntity> biens, string identityUserId) =>
        biens.Select(b => new LigneAnnonce
        {
            Id = b.Id,
            Titre = b.Titre,
            // Même photo principale que la liste des brouillons (BienRepository) : la première par ordre.
            ImagePrincipale = b.Images.OrderBy(i => i.Ordre).Select(i => i.Chemin).FirstOrDefault(),
            Rue = b.EstAdresseConfidentielle == true ? null : b.Rue,
            CodePostal = b.CodePostal,
            Localite = b.Localite,
            Prix = b.Prix,
            SurfaceHabitable = b.SurfaceHab,
            TypeTransaction = b.TypeTransaction.Libelle,
            StatutPublication = b.StatutPublication,
            EtatVente = b.EtatVente != null ? b.EtatVente.Libelle : null,
            DatePublication = b.DatePublication,
            EtatCommercialModifieLeUtc = b.EtatCommercialModifieLeUtc,
            AgentId = b.AnnonceurId,
            AgentPrenom = b.Annonceur.Prenom,
            AgentNom = b.Annonceur.Nom,
            AgentPhoto = b.Annonceur.PhotoProfil,
            EstAnnonceDuGestionnaire = b.Annonceur.IdentityUserId == identityUserId,
        });

    private static AnnonceAgence VersAnnonce(LigneAnnonce ligne) => new(
        ligne.Id,
        ligne.Titre ?? string.Empty,
        ligne.ImagePrincipale,
        new AdresseAnnonceAgence(ligne.Rue, ligne.CodePostal, ligne.Localite),
        new PrixAnnonceAgence(ligne.Prix, ligne.SurfaceHabitable, ligne.TypeTransaction),
        ligne.StatutPublication,
        // Même règle que la page personnelle : « À vendre » et « À louer » deviennent « Disponible ».
        // Un brouillon n'a pas encore d'état commercial (« Non renseigné »).
        ligne.StatutPublication == StatutAnnonce.Brouillon ? null : EtatsCommerciauxBien.Normaliser(ligne.EtatVente),
        ligne.EtatVente == ReferentielAnnoncesAgence.EtatVenteArchive,
        DerniereModification(ligne.DatePublication, ligne.EtatCommercialModifieLeUtc),
        new AgentResponsableAnnonce(ligne.AgentId, ligne.AgentPrenom, ligne.AgentNom, ligne.AgentPhoto),
        ligne.EstAnnonceDuGestionnaire);

    /// <summary>Le modèle n'a pas de date de modification : la plus récente des dates connues (publication, état).</summary>
    private static DateTime? DerniereModification(DateTime? publication, DateTime? etatCommercial) =>
        publication > etatCommercial || etatCommercial is null ? publication : etatCommercial;

    private static async Task<CompteursAnnoncesAgence> CompterParStatutAsync(
        IQueryable<BienEntity> biens,
        CancellationToken cancellationToken)
    {
        var compteurs = await biens
            .Select(b => new
            {
                b.StatutPublication,
                EtatVente = b.EtatVente != null ? b.EtatVente.Libelle : null,
            })
            .GroupBy(_ => 1)
            .Select(g => new CompteursAnnoncesAgence(
                g.Count(),
                g.Count(b => b.StatutPublication == StatutAnnonce.Publiee),
                g.Count(b => b.StatutPublication == StatutAnnonce.Brouillon),
                g.Count(b => b.StatutPublication == StatutAnnonce.Retiree || b.StatutPublication == StatutAnnonce.RetireeParModeration),
                g.Count(b => b.EtatVente == ReferentielAnnoncesAgence.EtatVenteArchive)))
            .FirstOrDefaultAsync(cancellationToken);

        return compteurs ?? CompteursAnnoncesAgence.Aucun;
    }

    private static async Task<IndicateursAnnoncesAgence> CalculerIndicateursAsync(
        IQueryable<BienEntity> biens,
        DateTime debutTrimestreUtc,
        CancellationToken cancellationToken)
    {
        var indicateurs = await biens
            .Select(b => new
            {
                b.StatutPublication,
                EtatVente = b.EtatVente != null ? b.EtatVente.Libelle : null,
                b.EtatCommercialModifieLeUtc,
            })
            .GroupBy(_ => 1)
            .Select(g => new IndicateursAnnoncesAgence(
                g.Count(b => b.StatutPublication == StatutAnnonce.Publiee),
                g.Count(b => b.StatutPublication == StatutAnnonce.Publiee && b.EtatVente == EtatsCommerciauxBien.SousOption),
                g.Count(b => b.StatutPublication == StatutAnnonce.Brouillon),
                g.Count(b => b.EtatVente == EtatsCommerciauxBien.Vendu && b.EtatCommercialModifieLeUtc >= debutTrimestreUtc)))
            .FirstOrDefaultAsync(cancellationToken);

        return indicateurs ?? IndicateursAnnoncesAgence.Aucun;
    }

    /// <summary>Colonnes lues en base pour une ligne de la liste.</summary>
    private sealed class LigneAnnonce
    {
        public int Id { get; init; }
        public string? Titre { get; init; }
        public string? ImagePrincipale { get; init; }
        public string? Rue { get; init; }
        public string? CodePostal { get; init; }
        public string? Localite { get; init; }
        public decimal? Prix { get; init; }
        public decimal? SurfaceHabitable { get; init; }
        public string TypeTransaction { get; init; } = string.Empty;
        public StatutAnnonce StatutPublication { get; init; }
        public string? EtatVente { get; init; }
        public DateTime? DatePublication { get; init; }
        public DateTime? EtatCommercialModifieLeUtc { get; init; }
        public int AgentId { get; init; }
        public string AgentPrenom { get; init; } = string.Empty;
        public string AgentNom { get; init; } = string.Empty;
        public string? AgentPhoto { get; init; }
        public bool EstAnnonceDuGestionnaire { get; init; }
    }
}
