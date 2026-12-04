using System.ComponentModel.DataAnnotations;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Champs modifiables du profil de l'agence (<c>PUT /api/gestion/agence</c>).
/// Ne contient volontairement ni le numéro BCE, ni le numéro IPI, ni le logo : ils ne peuvent pas être modifiés ici.
/// </summary>
public class ProfilAgenceRequestDto
{
    public string? Name { get; init; }
    public string? LegalForm { get; init; }
    public int? FoundedYear { get; init; }
    public string? StreetAndNumber { get; init; }
    public string? PostalCode { get; init; }
    public string? City { get; init; }
    public string? Region { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Website { get; init; }
    public string? OpeningHours { get; init; }
    public string? Description { get; init; }
    public List<string>? ServiceAreas { get; init; }
    public List<string>? PropertyTypes { get; init; }
    public List<string>? Languages { get; init; }
    public List<string>? Services { get; init; }
}

/// <summary>Profil complet renvoyé à l'agent gestionnaire : champs modifiables, BCE et IPI en lecture seule, logo.</summary>
public sealed class ProfilAgenceResponseDto : ProfilAgenceRequestDto
{
    public int Id { get; init; }
    public string? Bce { get; init; }
    public string? IpiNumber { get; init; }
    public string? LogoUrl { get; init; }
}

public sealed class DepotLogoAgenceRequestDto
{
    [Required]
    public IFormFile Fichier { get; set; } = null!;
}

public static class GestionAgenceDtoMapper
{
    public static ModificationProfilAgence ToDomain(ProfilAgenceRequestDto dto) => new()
    {
        Nom = dto.Name ?? string.Empty,
        FormeJuridique = dto.LegalForm,
        AnneeFondation = dto.FoundedYear,
        RueEtNumero = dto.StreetAndNumber,
        CodePostal = dto.PostalCode,
        Localite = dto.City,
        Region = dto.Region,
        Telephone = dto.Phone,
        Mail = dto.Email,
        SiteWeb = dto.Website,
        Horaires = dto.OpeningHours,
        Description = dto.Description,
        Perimetres = dto.ServiceAreas ?? [],
        Typologies = dto.PropertyTypes ?? [],
        Langues = dto.Languages ?? [],
        Services = dto.Services ?? [],
    };

    public static ProfilAgenceResponseDto ToDto(ProfilGestionAgence profil) => new()
    {
        Id = profil.Id,
        Name = profil.Nom,
        Bce = profil.Bce,
        IpiNumber = profil.NumeroIpi,
        LogoUrl = profil.Logo,
        LegalForm = profil.FormeJuridique,
        FoundedYear = profil.AnneeFondation,
        StreetAndNumber = profil.RueEtNumero,
        PostalCode = profil.CodePostal,
        City = profil.Localite,
        Region = profil.Region,
        Phone = profil.Telephone,
        Email = profil.Mail,
        Website = profil.SiteWeb,
        OpeningHours = profil.Horaires,
        Description = profil.Description,
        ServiceAreas = [.. profil.Perimetres],
        PropertyTypes = [.. profil.Typologies],
        Languages = [.. profil.Langues],
        Services = [.. profil.Services],
    };
}
