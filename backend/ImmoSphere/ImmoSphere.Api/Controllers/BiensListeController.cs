
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/accueil/biens")]
public sealed class BiensListeController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public BiensListeController(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Récupère les dernières annonces publiques.
    /// Ne modifie aucune donnée.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<BienResumeResponseDto>>> GetAsync(
        CancellationToken cancellationToken)
    {
        var biens = await _db.Biens
            .AsNoTracking()

            // Ne jamais exposer une annonce non publiée ni un bien déjà vendu.
            .Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee &&
                b.Prix != null &&
                (b.EtatVente == null || b.EtatVente.Libelle != EtatsCommerciauxBien.Vendu))

            .OrderByDescending(b => b.DatePublication)
            .ThenByDescending(b => b.Id)
            .Take(12)

            .Select(b => new BienResumeResponseDto
            {
                Id = b.Id,
                Titre = b.Titre ?? string.Empty,
                Prix = b.Prix ?? 0m,

                Localite = b.Localite ?? string.Empty,
                CodePostal = b.CodePostal ?? string.Empty,

                TypeBien = b.TypeBien != null
                    ? b.TypeBien.Libelle
                    : string.Empty,

                TypeTransaction = b.TypeTransaction != null
                    ? b.TypeTransaction.Libelle
                    : string.Empty,

                ImagePrincipale = b.Images
                    .OrderBy(image => image.Ordre)
                    .ThenBy(image => image.Id)
                    .Select(image => image.Chemin)
                    .FirstOrDefault(),

                Peb = b.PebBien != null
                    ? b.PebBien.Libelle
                    : null,
                ConsommationEnergie = b.ConsEnergie,
                CodeInsCommune = b.CodeInsCommune,

                NombreChambres = b.NbChambres ?? 0,
                NombreSallesDeBain = b.NbSdb ?? 0,
                SurfaceHabitable = b.SurfaceHab ?? 0m,

                Visite360 = b.Vues360.Any(),
                
                EtatCommercial = EtatsCommerciauxBien.Normaliser(
                b.EtatVente != null
                ? b.EtatVente.Libelle
                : null),

                AutoriseVisites = EtatsCommerciauxBien.AutoriseVisites(
                    b.EtatVente != null
                        ? b.EtatVente.Libelle
                        : null),
            })
            .ToListAsync(cancellationToken);

        foreach (var bien in biens)
        {
            string? region = ReferentielCommunes.TrouverRegion(
                bien.CodeInsCommune, bien.Localite, bien.CodePostal);
            bien.Region = region;
            bien.Peb = ClassePerformanceEnergetique.Calculer(
                region,
                bien.ConsommationEnergie is decimal consommation ? (double)consommation : null,
                bien.Peb,
                bien.CodePostal);
        }

        return Ok(biens);
    }
}
