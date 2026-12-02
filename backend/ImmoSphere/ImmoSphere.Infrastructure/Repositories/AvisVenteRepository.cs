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
/// Ventes d'un acheteur et son avis sur le vendeur (UC13). L'acheteur est toujours retrouvé
/// par le compte Identity du jeton (<c>utilisateur.identity_user_id</c>).
/// </summary>
public class AvisVenteRepository : IAvisVenteRepository
{
    private readonly ApplicationDbContext _context;

    public AvisVenteRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<AchatAvis>> GetAchatsAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        // Une seule requête projetée : bien, image principale, vendeur et avis éventuel.
        var lignes = await VentesDe(identityUserId)
            .OrderByDescending(vente => vente.DateVente)
            .ThenByDescending(vente => vente.Id)
            .Select(vente => new AchatAvisLigne
            {
                VenteId = vente.Id,
                DateVente = vente.DateVente,
                BienId = vente.BienId,
                TitreBien = vente.Bien.Titre,
                VilleBien = vente.Bien.Localite,
                ImageBien = vente.Bien.Images
                    .OrderBy(image => image.Ordre)
                    .ThenBy(image => image.Id)
                    .Select(image => image.Chemin)
                    .FirstOrDefault(),
                PrenomVendeur = vente.Vendeur.Prenom,
                NomVendeur = vente.Vendeur.Nom,
                Avis = _context.Avis
                    .Where(avis => avis.VenteId == vente.Id)
                    .Select(avis => new AvisVenteLigne
                    {
                        Id = avis.Id,
                        Note = avis.NbEtoiles ?? 0,
                        Libelle = avis.Libelle,
                        DatePublication = avis.DatePublication,
                    })
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return lignes.Select(AchatAvisMapper.ToDomain).ToList();
    }

    public Task<VenteAchetee?> FindVenteAcheteeAsync(
        string identityUserId,
        int venteId,
        CancellationToken cancellationToken = default) =>
        VentesDe(identityUserId)
            .Where(vente => vente.Id == venteId)
            .Select(vente => new VenteAchetee(
                vente.Id,
                vente.AcheteurId,
                vente.VendeurId,
                _context.Avis
                    .Where(avis => avis.VenteId == vente.Id)
                    .Select(avis => (int?)avis.Id)
                    .FirstOrDefault()))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<AvisVente> AddAsync(NouvelAvisVente avis, CancellationToken cancellationToken = default)
    {
        var entity = new AvisEntity
        {
            VenteId = avis.VenteId,
            AuteurId = avis.AuteurId,
            UtilisateurEvalueId = avis.VendeurId,
            NbEtoiles = avis.Note,
            Libelle = avis.Commentaire,
            DatePublication = avis.DatePublication,
        };
        _context.Avis.Add(entity);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                                           {
                                               SqlState: PostgresErrorCodes.UniqueViolation,
                                           })
        {
            // Deux publications simultanées : l'index unique sur avis.id_vente a refusé la seconde.
            throw new AvisAlreadyExistsException(avis.VenteId);
        }

        return new AvisVente
        {
            Id = entity.Id,
            Note = avis.Note,
            Commentaire = avis.Commentaire,
            DatePublication = avis.DatePublication,
        };
    }

    public async Task DeleteAsync(int venteId, int avisId, CancellationToken cancellationToken = default)
    {
        var avis = await _context.Avis
                       .SingleOrDefaultAsync(a => a.Id == avisId && a.VenteId == venteId, cancellationToken)
                   ?? throw new AvisNotFoundException(venteId);

        _context.Avis.Remove(avis);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Supprimé entre-temps par une autre requête.
            throw new AvisNotFoundException(venteId);
        }
    }

    private IQueryable<VenteEntity> VentesDe(string identityUserId) =>
        _context.Ventes
            .AsNoTracking()
            .Where(vente => vente.Acheteur.IdentityUserId == identityUserId);
}
