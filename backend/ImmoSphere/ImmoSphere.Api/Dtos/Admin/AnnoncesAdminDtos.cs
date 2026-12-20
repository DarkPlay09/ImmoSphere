using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Api.Dtos.Admin;

public sealed record OptionAgenceAdminDto(int Id, string Nom);

public sealed record AnnonceAdminResumeDto(
    int BienId,
    string Reference,
    string Titre,
    string? Localite,
    string? CodePostal,
    string? ImageUrl,
    decimal? Prix,
    string AnnonceurNom,
    int? AgenceId,
    string? AgenceNom,
    string TypeAnnonceur,
    string Etat,
    DateTimeOffset? DatePublicationUtc,
    int NombreSignalements);

public sealed record PageAnnoncesAdminResponseDto(
    IReadOnlyList<AnnonceAdminResumeDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    IReadOnlyList<OptionAgenceAdminDto> Agences);

public static class AnnoncesAdminDtoMapper
{
    public static PageAnnoncesAdminResponseDto ToDto(PageAnnoncesAdmin page) =>
        new(
            page.Elements.Select(ToDto).ToList(),
            page.Total,
            page.Page,
            page.TaillePage,
            page.TotalPages,
            page.Agences.Select(a => new OptionAgenceAdminDto(a.Id, a.Nom)).ToList());

    private static AnnonceAdminResumeDto ToDto(AnnonceAdminResume item) =>
        new(
            item.BienId,
            item.Reference,
            item.Titre,
            item.Localite,
            item.CodePostal,
            item.ImageUrl,
            item.Prix,
            item.AnnonceurNom,
            item.AgenceId,
            item.AgenceNom,
            item.TypeAnnonceur == TypeAnnonceurModeration.Agence ? "agence" : "particulier",
            item.EtatCode,
            item.DatePublicationUtc,
            item.NombreSignalements);
}
