using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Avis de l'agence vus par son gestionnaire (UC26, US 26.6) : mêmes avis que <see cref="AvisRepository"/>
/// (notés, reçus par un agent de l'agence), recherchés, comptés et paginés par la base, avec le bien vendu.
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
        var avis = Filtrer(AvisNotesDeLAgence(agenceId), recherche.Texte);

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
            })
            .ToListAsync(cancellationToken);

        return new ResultatRechercheAvis(total, lignes.Select(ToDomain).ToList());
    }

    private static AvisRecuParAgence ToDomain(AvisGestionLigne ligne) => new(
        AvisMapper.AvisToDomain(ligne.Avis),
        ligne.EstLieAUneVente
            ? new BienVenduAvis(ReferentielAvisGestion.CodeTypeBien(ligne.TypeBien), ligne.Localite?.Trim())
            : null);

    /// <summary>
    /// Recherche sans casse, traduite en SQL (<c>lower(...) LIKE ...</c>). Le nom de famille de l'auteur n'est
    /// jamais cherché : il n'est pas affiché, une recherche sur lui le révélerait.
    /// </summary>
    private static IQueryable<AvisEntity> Filtrer(IQueryable<AvisEntity> avis, string? texte)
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

    private IQueryable<AvisEntity> AvisNotesDeLAgence(int agenceId) =>
        _context.Avis
            .AsNoTracking()
            .Where(a => a.NbEtoiles != null
                        && a.UtilisateurEvalue != null
                        && a.UtilisateurEvalue.AgenceId == agenceId);

    /// <summary>Projection SQL d'un avis de l'agence et du bien de la vente évaluée.</summary>
    private sealed class AvisGestionLigne
    {
        public AvisLigne Avis { get; init; } = null!;
        public bool EstLieAUneVente { get; init; }
        public string? TypeBien { get; init; }
        public string? Localite { get; init; }
    }
}
