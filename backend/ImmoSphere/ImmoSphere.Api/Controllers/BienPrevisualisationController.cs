using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens")]
public sealed class BienPrevisualisationController : ControllerBase
{
    private readonly IBienService _bienService;
    private readonly IBienPhotoService _photoService;
    private readonly IBienMediaService _mediaService;

    public BienPrevisualisationController(
        IBienService bienService,
        IBienPhotoService photoService,
        IBienMediaService mediaService)
    {
        _bienService = bienService;
        _photoService = photoService;
        _mediaService = mediaService;
    }

    [HttpGet("{id:int}/brouillon/previsualisation")]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
        Roles = RoleNames.ProprietaireParticulier + ","
            + RoleNames.AgentImmobilier + ","
            + RoleNames.AgentGestionnaire)]
    public async Task<IActionResult> GetAsync(
        int id,
        CancellationToken cancellationToken)
    {
        string? identity = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identity))
        {
            return Unauthorized(new
            {
                code = "authentication_required",
                message = "Session invalide."
            });
        }

        BrouillonBienDetail? draft = await _bienService.GetDraftAsync(
            identity,
            id,
            cancellationToken);
        if (draft is null)
        {
            return NotFound(new
            {
                code = "draft_not_found",
                message = "Le brouillon est introuvable."
            });
        }

        ResultatCompletudeBrouillon completeness =
            (await _bienService.GetDraftCompletenessAsync(
                identity,
                id,
                cancellationToken))!;
        IReadOnlyList<PhotoBrouillon> photos =
            (await _photoService.GetAsync(
                identity,
                id,
                cancellationToken))!;
        IReadOnlyList<Vue360Brouillon> vues360 =
            (await _mediaService.GetVues360Async(identity, id, cancellationToken))!;

        return Ok(new PrevisualisationBrouillonResponseDto(
            ToDto(draft),
            photos.Select(p => new PhotoBrouillonResponseDto(
                p.Id,
                p.Chemin,
                p.Ordre,
                p.TexteAlternatif)).ToList(),
            vues360.Select(v => new Vue360BrouillonResponseDto(
                v.Id,
                v.Libelle,
                v.Chemin,
                v.Ordre,
                v.TexteAlternatif)).ToList(),
            new CompletudeBrouillonResponseDto(
                completeness.EstComplet,
                completeness.ChampsManquants)));
    }

    private static BrouillonBienDetailResponseDto ToDto(
        BrouillonBienDetail draft)
    {
        bool hideAddress = draft.AdresseConfidentielle is true;
        return new BrouillonBienDetailResponseDto
        {
            Id = draft.Id,
            Titre = draft.Titre,
            Description = draft.Description,
            Rue = hideAddress ? null : draft.Rue,
            Numero = hideAddress ? null : draft.Numero,
            Boite = hideAddress ? null : draft.Boite,
            CodePostal = draft.CodePostal,
            Localite = draft.Localite,
            AnneeConstruction = draft.AnneeConstruction,
            ConsommationEnergie = draft.ConsommationEnergie,
            NumeroPeb = draft.NumeroPeb,
            CheminPeb = draft.CheminPeb,
            Prix = draft.Prix,
            Etage = draft.Etage,
            SurfaceHabitable = draft.SurfaceHabitable,
            SurfaceJardin = draft.SurfaceJardin,
            SurfaceTerrain = draft.SurfaceTerrain,
            SurfaceTerrasse = draft.SurfaceTerrasse,
            NombreChambres = draft.NombreChambres,
            NombreSallesDeBain = draft.NombreSallesDeBain,
            NombreToilettes = draft.NombreToilettes,
            NombreEtages = draft.NombreEtages,
            Garage = draft.Garage,
            Parking = draft.Parking,
            Jardin = draft.Jardin,
            Terrasse = draft.Terrasse,
            Balcon = draft.Balcon,
            Cave = draft.Cave,
            Grenier = draft.Grenier,
            Ascenseur = draft.Ascenseur,
            Piscine = draft.Piscine,
            Cheminee = draft.Cheminee,
            AdresseConfidentielle = draft.AdresseConfidentielle,
            TypeBienId = draft.TypeBienId,
            TypeTransactionId = draft.TypeTransactionId,
            PebBienId = draft.PebBienId,
            EtatId = draft.EtatId,
            EtatVenteId = draft.EtatVenteId,
            TypeConfigurationId = draft.TypeConfigurationId,
            ProvinceId = draft.ProvinceId,
            TypeChauffageId = draft.TypeChauffageId
        };
    }
}
