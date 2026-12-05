using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Avis et réponses officielles de l'agence vus par son gestionnaire (UC26, US 26.6 + UC23) :
/// mêmes avis que <see cref="AvisRepository"/> (notés, reçus par un agent de l'agence),
/// filtrés par texte et par état de réponse, comptés et paginés par la base, avec le bien vendu et la réponse.
/// </summary>
public sealed class AvisGestionAgenceRepository : IAvisGestionAgenceRepository
{
    private readonly ApplicationDbContext _context;

    public AvisGestionAgenceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ResultatRechercheAvis> RechercherAsync(
        int agenceId,
        RechercheAvisAgence recherche,
        CancellationToken cancellationToken)
    {
        var avis = FiltrerParStatut(FiltrerParTexte(AvisNotesDeLAgence(agenceId), recherche.Texte), recherche.Statut);

        int total = await avis.CountAsync(cancellationToken);
        if (recherche.Offset >= total)
        {
            return new ResultatRechercheAvis(total, []);
        }

        var lignes = await avis
            .OrderByDescending(a => a.DatePublication)
            .ThenByDescending(a => a.Id)
            .Skip(recherche.Offset)
            .Take(recherche.Nombre)
            .Select(a => new AvisGestionLigne
            {
                Avis = new AvisLigne
                {
                    Id = a.Id,
                    Note = a.NbEtoiles!.Value,
                    Libelle = a.Libelle,
                    DatePublication = a.DatePublication,
                    PrenomAuteur = a.Auteur != null ? a.Auteur.Prenom : null,
                    NomAuteur = a.Auteur != null ? a.Auteur.Nom : null,
                },
                EstLieAUneVente = a.Vente != null,
                TypeBien = a.Vente != null ? a.Vente.Bien.TypeBien.Libelle : null,
                Localite = a.Vente != null ? a.Vente.Bien.Localite : null,
                NomAgence = a.UtilisateurEvalue != null && a.UtilisateurEvalue.Agence != null
                    ? a.UtilisateurEvalue.Agence.Nom
                    : null,
                Reponse = _context.ReponsesAvis
                    .Where(r => r.AvisId == a.Id)
                    .Select(r => new ReponseAvisLigne
                    {
                        Texte = r.Texte,
                        DatePublication = r.DatePublication,
                        DateModification = r.DateModification,
                    })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return new ResultatRechercheAvis(total, lignes.Select(ToDomain).ToList());
    }

    public Task<int> CompterAvisRepondusAsync(int agenceId, CancellationToken cancellationToken) =>
        AvisNotesDeLAgence(agenceId)
            .CountAsync(a => _context.ReponsesAvis.Any(r => r.AvisId == a.Id), cancellationToken);

    public async Task<ReponseAvis> PublierReponseAsync(
        int agenceId,
        int avisId,
        string identityUserId,
        string texte,
        DateTime datePublicationUtc,
        CancellationToken cancellationToken)
    {
        var cible = await AvisNotesDeLAgence(agenceId)
            .Where(a => a.Id == avisId)
            .Select(a => new
            {
                NomAgence = a.UtilisateurEvalue != null && a.UtilisateurEvalue.Agence != null
                    ? a.UtilisateurEvalue.Agence.Nom
                    : string.Empty,
                DejaRepondu = _context.ReponsesAvis.Any(r => r.AvisId == a.Id),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AvisAgenceIntrouvableException(avisId);

        if (cible.DejaRepondu)
        {
            throw new AvisDejaReponduException(avisId);
        }

        int? auteurId = await FindUtilisateurIdAsync(identityUserId, cancellationToken);
        var entity = new ReponseAvisEntity
        {
            AvisId = avisId,
            AuteurId = auteurId,
            Texte = texte,
            DatePublication = datePublicationUtc,
            DateModification = null,
        };
        _context.ReponsesAvis.Add(entity);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Deux gestionnaires ont répondu en même temps : l'index unique sur reponse_avis.id_avis refuse le second.
            throw new AvisDejaReponduException(avisId);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // L'avis a été supprimé entre-temps.
            throw new AvisAgenceIntrouvableException(avisId);
        }

        return new ReponseAvis(texte, cible.NomAgence.Trim(), datePublicationUtc, null);
    }

    public async Task<ReponseAvis> ModifierReponseAsync(
        int agenceId,
        int avisId,
        string identityUserId,
        string texte,
        DateTime dateModificationUtc,
        CancellationToken cancellationToken)
    {
        var cible = await AvisNotesDeLAgence(agenceId)
            .Where(a => a.Id == avisId)
            .Select(a => new
            {
                NomAgence = a.UtilisateurEvalue != null && a.UtilisateurEvalue.Agence != null
                    ? a.UtilisateurEvalue.Agence.Nom
                    : string.Empty,
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AvisAgenceIntrouvableException(avisId);

        var reponse = await _context.ReponsesAvis
            .SingleOrDefaultAsync(r => r.AvisId == avisId, cancellationToken)
            ?? throw new ReponseAvisIntrouvableException(avisId);

        reponse.Texte = texte;
        reponse.AuteurId = await FindUtilisateurIdAsync(identityUserId, cancellationToken);
        reponse.DateModification = dateModificationUtc;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReponseAvisIntrouvableException(avisId);
        }

        return new ReponseAvis(
            reponse.Texte,
            cible.NomAgence.Trim(),
            AvisMapper.EnUtc(reponse.DatePublication),
            dateModificationUtc);
    }

    private Task<int?> FindUtilisateurIdAsync(string identityUserId, CancellationToken cancellationToken) =>
        _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private static AvisRecuParAgence ToDomain(AvisGestionLigne ligne) => new(
        AvisMapper.AvisToDomain(ligne.Avis),
        ligne.EstLieAUneVente
            ? new BienVenduAvis(ReferentielAvisGestion.CodeTypeBien(ligne.TypeBien), ligne.Localite?.Trim())
            : null,
        ligne.Reponse is { } reponse
            ? new ReponseAvis(
                reponse.Texte.Trim(),
                ligne.NomAgence?.Trim() ?? string.Empty,
                AvisMapper.EnUtc(reponse.DatePublication),
                reponse.DateModification is { } modifiee ? AvisMapper.EnUtc(modifiee) : null)
            : null);

    /// <summary>
    /// Recherche sans casse, traduite en SQL (<c>lower(...) LIKE ...</c>). Le nom de famille de l'auteur n'est
    /// jamais cherché : il n'est pas affiché, une recherche sur lui le révélerait.
    /// </summary>
    private static IQueryable<AvisEntity> FiltrerParTexte(IQueryable<AvisEntity> avis, string? texte)
    {
        if (texte is null)
        {
            return avis;
        }

        string motif = texte.ToLower();
        return avis.Where(a =>
            (a.Auteur != null && a.Auteur.Prenom.ToLower().Contains(motif))
            || (a.Libelle != null && a.Libelle.ToLower().Contains(motif))
            || (a.Vente != null && a.Vente.Bien.Localite != null && a.Vente.Bien.Localite.ToLower().Contains(motif)));
    }

    private IQueryable<AvisEntity> FiltrerParStatut(IQueryable<AvisEntity> avis, StatutReponseAvis statut) =>
        statut switch
        {
            StatutReponseAvis.SansReponse => avis.Where(a => !_context.ReponsesAvis.Any(r => r.AvisId == a.Id)),
            StatutReponseAvis.AvecReponse => avis.Where(a => _context.ReponsesAvis.Any(r => r.AvisId == a.Id)),
            _ => avis,
        };

    private IQueryable<AvisEntity> AvisNotesDeLAgence(int agenceId) =>
        _context.Avis
            .AsNoTracking()
            .Where(a => a.NbEtoiles != null
                        && a.UtilisateurEvalue != null
                        && a.UtilisateurEvalue.AgenceId == agenceId);

    /// <summary>Projection SQL d'un avis de l'agence, du bien vendu et de la réponse éventuelle.</summary>
    private sealed class AvisGestionLigne
    {
        public AvisLigne Avis { get; init; } = null!;
        public bool EstLieAUneVente { get; init; }
        public string? TypeBien { get; init; }
        public string? Localite { get; init; }
        public string? NomAgence { get; init; }
        public ReponseAvisLigne? Reponse { get; init; }
    }

    private sealed class ReponseAvisLigne
    {
        public string Texte { get; init; } = string.Empty;
        public DateTime DatePublication { get; init; }
        public DateTime? DateModification { get; init; }
    }
}
