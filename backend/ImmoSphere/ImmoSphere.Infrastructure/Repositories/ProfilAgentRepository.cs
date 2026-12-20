using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Profil de l'agent connecté (UC26, US 26.10), lu en une seule requête SQL : identité, agence et chiffres.
/// Mêmes règles que l'espace agence : annonce active = publiée, visite = rendez-vous accepté sur un bien de
/// l'agent, note = avis notés dont l'agent est l'utilisateur évalué.
/// </summary>
public sealed class ProfilAgentRepository : IProfilAgentRepository
{
    private readonly ApplicationDbContext _db;

    public ProfilAgentRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ProfilAgent?> GetProfilAsync(string identityUserId, PeriodeMois mois, CancellationToken cancellationToken)
    {
        var ligne = await _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId && u.Agence != null)
            .Select(u => new ProfilAgentLigne
            {
                Identite = new IdentiteAgent(
                    u.Prenom,
                    u.Nom,
                    u.IdentityUser.Email ?? string.Empty,
                    u.IdentityUser.EmailConfirmed,
                    u.Telephone,
                    u.PhotoProfil,
                    _db.UserRoles.Any(ur => ur.UserId == identityUserId
                        && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.AgentGestionnaire)),
                    u.NumeroEntreprise,
                    u.NumeroAgrement),
                Agence = new AgenceDeLAgent(u.Agence!.Id, u.Agence.Nom, u.Agence.NumeroIpi, u.Agence.Logo),
                AnnoncesActives = _db.Biens.Count(b =>
                    b.AnnonceurId == u.Id && b.StatutPublication == StatutAnnonce.Publiee),
                VisitesCeMois = _db.RendezVous.Count(r =>
                    r.Bien != null && r.Bien.AnnonceurId == u.Id
                    && r.StatutRendezVous != null && r.StatutRendezVous.Libelle == StatutsRendezVous.Accepte
                    && r.DateHeure >= mois.DebutUtc && r.DateHeure < mois.FinUtc),
                NombreAvis = _db.Avis.Count(a => a.UtilisateurEvalueId == u.Id && a.NbEtoiles != null),
                NoteMoyenne = _db.Avis
                    .Where(a => a.UtilisateurEvalueId == u.Id && a.NbEtoiles != null)
                    .Average(a => (double?)a.NbEtoiles),
            })
            .FirstOrDefaultAsync(cancellationToken);

        return ligne is null
            ? null
            : new ProfilAgent(
                ligne.Identite,
                ligne.Agence,
                new StatistiquesAgent(ligne.AnnoncesActives, ligne.VisitesCeMois, ligne.NoteMoyenne, ligne.NombreAvis));
    }

    /// <summary>Projection SQL du profil, avant assemblage des chiffres.</summary>
    private sealed class ProfilAgentLigne
    {
        public IdentiteAgent Identite { get; init; } = null!;
        public AgenceDeLAgent Agence { get; init; } = null!;
        public int AnnoncesActives { get; init; }
        public int VisitesCeMois { get; init; }
        public int NombreAvis { get; init; }
        public double? NoteMoyenne { get; init; }
    }
}
