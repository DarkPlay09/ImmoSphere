using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>Page « Mon profil » de l'espace agence (<c>GET /api/gestion/agence/mon-profil</c>).</summary>
public sealed record ProfilAgentResponseDto(
    string GivenName,
    string Name,
    string Email,
    bool EmailVerified,
    string? PhoneNumber,
    string? PhotoUrl,
    bool IsManager,
    ProfilAgentAgencyDto Agency,
    ProfilAgentStatsDto Stats,
    string? EnterpriseNumber = null,
    string? ApprovalNumber = null);

/// <summary>Agence de l'agent : nom, numéro IPI de l'agence et logo.</summary>
public sealed record ProfilAgentAgencyDto(int Id, string Name, string? IpiNumber, string? LogoUrl);

/// <summary>
/// <c>ActiveListings</c> : annonces publiées de l'agent ; <c>VisitsThisMonth</c> : visites acceptées du mois en
/// cours ; <c>AverageRating</c> : note moyenne sur 5, <c>null</c> sans avis noté.
/// </summary>
public sealed record ProfilAgentStatsDto(int ActiveListings, int VisitsThisMonth, double? AverageRating, int ReviewCount);

public static class ProfilAgentDtoMapper
{
    public static ProfilAgentResponseDto ToDto(ProfilAgent profil) => new(
        profil.Identite.Prenom,
        profil.Identite.Nom,
        profil.Identite.Email,
        profil.Identite.EmailVerifie,
        profil.Identite.Telephone,
        profil.Identite.Photo,
        profil.Identite.EstGestionnaire,
        new ProfilAgentAgencyDto(profil.Agence.Id, profil.Agence.Nom, profil.Agence.NumeroIpi, profil.Agence.Logo),
        new ProfilAgentStatsDto(
            profil.Statistiques.AnnoncesActives,
            profil.Statistiques.VisitesCeMois,
            profil.Statistiques.NoteMoyenne,
            profil.Statistiques.NombreAvis),
        profil.Identite.NumeroEntreprise,
        profil.Identite.NumeroAgrement);
}
