using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Api.Dtos.Admin;

public sealed record AccesAdminResponseDto(
    int Id,
    string Prenom,
    string Nom,
    string Email);

public sealed record AdministrateurResponseDto(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    DateTimeOffset? DateAttribution,
    string Statut,
    bool EstUtilisateurCourant);

public sealed record PageAdministrateursResponseDto(
    IReadOnlyList<AdministrateurResponseDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public sealed record CandidatAdministrateurResponseDto(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    string? RolePrincipal,
    bool EstDejaAdministrateur,
    bool EstEligible,
    string? RaisonIneligibilite);

public sealed record AttribuerAdminRequestDto(int UtilisateurId);

public static class AdminDtoMapper
{
    public static AccesAdminResponseDto ToDto(AccesAdministrateur acces) =>
        new(acces.Id, acces.Prenom, acces.Nom, acces.Email);

    public static AdministrateurResponseDto ToDto(AdministrateurCompte compte, string currentIdentityUserId) =>
        new(
            compte.Id,
            compte.Prenom,
            compte.Nom,
            compte.Email,
            compte.DateAttribution,
            compte.Statut == StatutAdministrateur.Actif ? "active" : "pending",
            string.Equals(compte.IdentityUserId, currentIdentityUserId, StringComparison.Ordinal));

    public static PageAdministrateursResponseDto ToDto(PageAdministrateurs page, string currentIdentityUserId) =>
        new(
            page.Elements.Select(e => ToDto(e, currentIdentityUserId)).ToList(),
            page.Total,
            page.Page,
            page.TaillePage,
            page.TotalPages);

    public static CandidatAdministrateurResponseDto ToDto(CandidatAdministrateur candidat) =>
        new(
            candidat.Id,
            candidat.Prenom,
            candidat.Nom,
            candidat.Email,
            candidat.RolePrincipal,
            candidat.EstDejaAdministrateur,
            candidat.EstEligible,
            candidat.RaisonIneligibilite switch
            {
                RaisonIneligibiliteAdmin.DejaAdministrateur => ApiErrorCodes.AdminAlreadyExists,
                RaisonIneligibiliteAdmin.RoleProfessionnelExistant => ApiErrorCodes.AccountAlreadyHasRole,
                _ => null,
            });
}
