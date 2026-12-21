using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Accès aux demandes professionnelles (UC 39). Les demandes en attente viennent de leurs tables d'origine
/// (<c>DemandesCreationAgence</c> sans décision, <c>notaire</c> avec une demande de vérification ouverte) ;
/// les demandes traitées viennent de <c>decision_demande_pro</c>. Les trois sources sont réunies en SQL
/// (UNION ALL) pour filtrer, trier et paginer côté base.
/// </summary>
public sealed partial class DemandesProRepository : IDemandesProRepository, IAgencyRequestRepository
{
    private const string StatutEnAttente = "EN_ATTENTE";

    private readonly ApplicationDbContext _db;

    public DemandesProRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageDemandesPro> ListAsync(
        RechercheDemandesPro recherche,
        CancellationToken cancellationToken = default)
    {
        var compteurs = new CompteursDemandesPro(
            await CountEnAttenteAsync(cancellationToken),
            await Decisions(ReglesDemandesPro.StatutAcceptee).CountAsync(cancellationToken),
            await Decisions(ReglesDemandesPro.StatutRefusee).CountAsync(cancellationToken));

        var source = Lignes(recherche.Statut);
        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            source = source.Where(l =>
                (l.Prenom + " " + l.Nom).ToLower().Contains(motif)
                || l.EntiteNom.ToLower().Contains(motif)
                || l.Reference.ToLower().Contains(motif)
                || (l.Localite != null && l.Localite.ToLower().Contains(motif)));
        }

        int total = await source.CountAsync(cancellationToken);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        var lignes = await Trier(source)
            .Skip((recherche.Page - 1) * recherche.TaillePage)
            .Take(recherche.TaillePage)
            .ToListAsync(cancellationToken);

        return new PageDemandesPro(
            lignes.Select(ToResume).ToList(), total, recherche.Page, recherche.TaillePage, totalPages, compteurs);
    }

    public async Task<IReadOnlyList<DemandeProResume>> ListRecentesEnAttenteAsync(
        int nombre,
        CancellationToken cancellationToken = default)
    {
        var lignes = await Trier(Lignes(StatutDemandePro.EnAttente)).Take(nombre).ToListAsync(cancellationToken);
        return lignes.Select(ToResume).ToList();
    }

    public async Task<int> CountEnAttenteAsync(CancellationToken cancellationToken = default) =>
        await AgencesEnAttente().CountAsync(cancellationToken)
        + await NotairesEnAttente().CountAsync(cancellationToken);

    private IQueryable<LigneDemandePro> Lignes(StatutDemandePro? statut) => statut switch
    {
        StatutDemandePro.EnAttente => LignesEnAttente(),
        StatutDemandePro.Acceptee => LignesDecidees(ReglesDemandesPro.StatutAcceptee),
        StatutDemandePro.Refusee => LignesDecidees(ReglesDemandesPro.StatutRefusee),
        _ => LignesEnAttente()
            .Concat(LignesDecidees(ReglesDemandesPro.StatutAcceptee))
            .Concat(LignesDecidees(ReglesDemandesPro.StatutRefusee)),
    };

    private static IQueryable<LigneDemandePro> Trier(IQueryable<LigneDemandePro> source) =>
        source.OrderBy(l => l.DateDemande == null)
            .ThenByDescending(l => l.DateDemande)
            .ThenBy(l => l.Reference);

    private IQueryable<LigneDemandePro> LignesEnAttente() =>
        AgencesEnAttente().Select(d => new LigneDemandePro
        {
            TypeDemande = ReglesDemandesPro.CodeTypeCreationAgence,
            Reference = d.Id.ToString(),
            Prenom = d.Utilisateur != null ? d.Utilisateur.Prenom : string.Empty,
            Nom = d.Utilisateur != null ? d.Utilisateur.Nom : string.Empty,
            EntiteNom = d.Nom,
            Localite = d.Localite,
            CodePostal = d.CodePostal,
            DateDemande = d.DateDemandeUtc,
            Statut = StatutEnAttente,
        })
        .Concat(NotairesEnAttente().Select(n => new LigneDemandePro
        {
            TypeDemande = ReglesDemandesPro.CodeTypeVerificationNotaire,
            Reference = n.VerificationRequestId!.Value.ToString(),
            Prenom = n.User.Prenom,
            Nom = n.User.Nom,
            EntiteNom = n.User.Nom,
            Localite = n.City,
            CodePostal = n.PostalCode,
            DateDemande = null,
            Statut = StatutEnAttente,
        }));

    private IQueryable<LigneDemandePro> LignesDecidees(string statut) =>
        Decisions(statut).Select(d => new LigneDemandePro
        {
            TypeDemande = d.TypeDemande,
            Reference = d.Reference,
            Prenom = d.Demandeur != null ? d.Demandeur.Prenom : string.Empty,
            Nom = d.Demandeur != null ? d.Demandeur.Nom : string.Empty,
            EntiteNom = d.EntiteNom,
            Localite = d.Localite,
            CodePostal = d.CodePostal,
            DateDemande = d.DateDemandeUtc,
            Statut = d.Statut,
        });

    private IQueryable<DecisionDemandeProEntity> Decisions(string statut) =>
        _db.DecisionsDemandesPro.AsNoTracking().Where(d => d.Statut == statut);

    private IQueryable<DemandeCreationAgenceEntity> AgencesEnAttente() =>
        _db.DemandesCreationAgence.AsNoTracking()
            .Where(d => !_db.DecisionsDemandesPro.Any(x =>
                x.TypeDemande == ReglesDemandesPro.CodeTypeCreationAgence && x.Reference == d.Id.ToString()));

    private IQueryable<NotaryEntity> NotairesEnAttente() =>
        _db.Notaries.AsNoTracking()
            .Where(n => n.VerificationRequestId != null && !n.IsVerified
                && _db.UserRoles.Any(ur => ur.UserId == n.User.IdentityUserId
                    && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.Notaire)));

    private static DemandeProResume ToResume(LigneDemandePro ligne) => new(
        ReglesDemandesPro.ParserType(ligne.TypeDemande) ?? TypeDemandePro.CreationAgence,
        ligne.Reference,
        ligne.Prenom,
        ligne.Nom,
        ligne.EntiteNom,
        ligne.Localite,
        ligne.CodePostal,
        ligne.DateDemande is null ? null : ToUtcOffset(ligne.DateDemande.Value),
        ToStatut(ligne.Statut));

    private static StatutDemandePro ToStatut(string statut) => statut switch
    {
        ReglesDemandesPro.StatutAcceptee => StatutDemandePro.Acceptee,
        ReglesDemandesPro.StatutRefusee => StatutDemandePro.Refusee,
        _ => StatutDemandePro.EnAttente,
    };

    private static string ToStatutStocke(StatutDemandePro statut) => statut == StatutDemandePro.Acceptee
        ? ReglesDemandesPro.StatutAcceptee
        : ReglesDemandesPro.StatutRefusee;

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));

    /// <summary>Forme commune des trois sources, nécessaire au UNION ALL.</summary>
    private sealed class LigneDemandePro
    {
        public string TypeDemande { get; init; } = string.Empty;
        public string Reference { get; init; } = string.Empty;
        public string Prenom { get; init; } = string.Empty;
        public string Nom { get; init; } = string.Empty;
        public string EntiteNom { get; init; } = string.Empty;
        public string? Localite { get; init; }
        public string? CodePostal { get; init; }
        public DateTime? DateDemande { get; init; }
        public string Statut { get; init; } = string.Empty;
    }
}
