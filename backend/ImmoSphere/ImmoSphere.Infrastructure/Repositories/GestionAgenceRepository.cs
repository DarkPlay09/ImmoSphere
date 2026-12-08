using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Profil de l'agence de l'agent gestionnaire (UC26). Un gestionnaire est un utilisateur qui a le rôle
/// Identity « Agent gestionnaire » ; son agence est celle à laquelle son profil est rattaché.
/// </summary>
public sealed class GestionAgenceRepository : IGestionAgenceRepository
{
    private readonly ApplicationDbContext _db;

    public GestionAgenceRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken) =>
        _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new GestionnaireAgence(
                _db.UserRoles.Any(ur => ur.UserId == identityUserId
                    && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.AgentGestionnaire)),
                u.AgenceId,
                _db.UserRoles.Any(ur => ur.UserId == identityUserId
                    && _db.Roles.Any(r => r.Id == ur.RoleId
                        && (r.Name == RoleNames.AgentGestionnaire || r.Name == RoleNames.AgentImmobilier))),
                u.Id))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken) =>
        _db.Agences
            .AsNoTracking()
            .Where(a => a.Id == agenceId)
            .Select(a => new ProfilGestionAgence
            {
                Id = a.Id,
                Nom = a.Nom,
                Bce = a.Bce,
                NumeroIpi = a.NumeroIpi,
                FormeJuridique = a.FormeJuridique,
                AnneeFondation = a.AnneeFondation,
                // Les adresses existantes séparent rue et numéro : l'écran les présente en un seul champ.
                RueEtNumero = a.Numero == null || a.Numero == "" ? a.Rue : a.Rue + ", " + a.Numero,
                CodePostal = a.CodePostal,
                Localite = a.Localite,
                Region = a.Region,
                Telephone = a.NumeroTel,
                Mail = a.Mail,
                SiteWeb = a.LienPlateforme,
                Horaires = a.Horaires,
                Description = a.Description,
                Logo = a.Logo,
                Perimetres = a.Perimetres,
                Typologies = a.Typologies,
                Langues = a.Langues,
                Services = a.Services,
            })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> UpdateProfilAsync(
        int agenceId,
        ModificationProfilAgence modification,
        CancellationToken cancellationToken)
    {
        var agence = await _db.Agences.FirstOrDefaultAsync(a => a.Id == agenceId, cancellationToken);
        if (agence is null)
        {
            return false;
        }

        // Seuls les champs de la modification sont copiés : BCE, IPI et logo restent intacts.
        agence.Nom = modification.Nom;
        agence.FormeJuridique = modification.FormeJuridique;
        agence.AnneeFondation = modification.AnneeFondation;
        agence.Rue = modification.RueEtNumero;
        agence.Numero = null;
        agence.CodePostal = modification.CodePostal;
        agence.Localite = modification.Localite;
        agence.Region = modification.Region;
        agence.NumeroTel = modification.Telephone;
        agence.Mail = modification.Mail;
        agence.LienPlateforme = modification.SiteWeb;
        agence.Horaires = modification.Horaires;
        agence.Description = modification.Description;
        agence.Perimetres = [.. modification.Perimetres];
        agence.Typologies = [.. modification.Typologies];
        agence.Langues = [.. modification.Langues];
        agence.Services = [.. modification.Services];

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken)
    {
        var agence = await _db.Agences.FirstAsync(a => a.Id == agenceId, cancellationToken);
        string? ancien = agence.Logo;
        agence.Logo = chemin;
        await _db.SaveChangesAsync(cancellationToken);
        return ancien;
    }
}
