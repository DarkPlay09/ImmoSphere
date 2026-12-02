using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using ImmoSphere.Api.Dtos.Biens;
using ImmoSphere.Api.Mappers;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/biens")]
public class BienController : ControllerBase
{
    private readonly IBienService _bienService;

    public BienController(IBienService bienService)
    {
        _bienService = bienService;
    }

    // ==========================================
    // CRÉATION D'UN BROUILLON
    // ==========================================

    [HttpPost]
    [Authorize(
        AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme,
        Roles = RoleNames.ProprietaireParticulier + ","
            + RoleNames.AgentImmobilier + ","
            + RoleNames.AgentGestionnaire)]
    public async Task<IActionResult> CreateDraftAsync(
        [FromBody] CreationBrouillonBienRequestDto request,
        CancellationToken cancellationToken)
    {
        string? identityUserId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new
            {
                code = "authentication_required",
                message = "Session invalide."
            });
        }

        try
        {
            ResultatCreationBrouillonBien result =
                await _bienService.CreateDraftAsync(
                    identityUserId,
                    request.TypeBienId,
                    request.TypeTransactionId,
                    cancellationToken);

            return MapDraftCreationResult(result);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new
            {
                code = "invalid_identifier",
                message = exception.Message
            });
        }
    }
    
    
    // ==========================================
    // RECHERCHE DES BIENS
    // ==========================================

    [HttpGet]
    public async Task<ActionResult<RechercheBiensResponseDto>> SearchAsync(
        [FromQuery] RechercheBiensQueryDto request,
        CancellationToken cancellationToken)
    {
        var criteres = new CriteresRechercheBiens
        {
            Recherche = request.Recherche,
            Localite = request.Localite,
            CodePostal = request.CodePostal,

            ProvinceId = request.ProvinceId,
            TypeTransactionId = request.TypeTransactionId,
            TypeBienId = request.TypeBienId,
            PebBienId = request.PebBienId,
            EtatId = request.EtatId,

            PrixMin = request.PrixMin,
            PrixMax = request.PrixMax,

            SurfaceMin = request.SurfaceMin,
            SurfaceMax = request.SurfaceMax,

            NbChambresMin = request.NbChambresMin,
            NbSdbMin = request.NbSdbMin,

            Garage = request.Garage,
            Parking = request.Parking,
            Jardin = request.Jardin,
            Terrasse = request.Terrasse,
            Balcon = request.Balcon,
            Ascenseur = request.Ascenseur,
            Piscine = request.Piscine,

            Tri = request.Tri,
            Page = request.Page,
            TaillePage = request.TaillePage
        };
        
        // Recherche dans PostgreSQL.
        ResultatRechercheBiens resultat = await _bienService.SearchAsync(criteres, cancellationToken);
        
        // Conversion vers le DTO HTTP.
        RechercheBiensResponseDto response = BienResponseMapper.ToSearchResponseDto(resultat);
        
        return Ok(response);
    }
    
    
    // ==========================================
    // DÉTAIL D'UN BIEN
    // ==========================================
    
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BienDetailResponseDto>> GetPublishedBienByIdAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            Bien bien = await _bienService.GetPublishedBienByIdAsync(
                id,
                cancellationToken
            );

            BienDetailResponseDto response =
                BienResponseMapper.ToDetailResponseDto(bien);

            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private IActionResult MapDraftCreationResult(
        ResultatCreationBrouillonBien result)
    {
        return result.Statut switch
        {
            StatutCreationBrouillonBien.Cree
                when result.BienId is int id =>
                StatusCode(
                    StatusCodes.Status201Created,
                    new CreationBrouillonBienResponseDto(
                        id,
                        nameof(StatutAnnonce.Brouillon))),

            StatutCreationBrouillonBien.UtilisateurIntrouvable =>
                StatusCode(
                    StatusCodes.Status403Forbidden,
                    new
                    {
                        code = "user_profile_not_found",
                        message = "Profil utilisateur introuvable."
                    }),

            StatutCreationBrouillonBien.TypeBienIntrouvable =>
                NotFound(new
                {
                    code = "property_type_not_found",
                    message = "Le type de bien est introuvable."
                }),

            StatutCreationBrouillonBien.TypeTransactionIntrouvable =>
                NotFound(new
                {
                    code = "transaction_type_not_found",
                    message = "Le type de transaction est introuvable."
                }),

            _ => throw new InvalidOperationException(
                "Résultat de création inattendu.")
        };
    }
}
