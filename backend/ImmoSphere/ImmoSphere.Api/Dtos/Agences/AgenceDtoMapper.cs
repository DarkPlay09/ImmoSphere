using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Api.Dtos.Agences;

/// <summary>Conversions domaine → DTO.</summary>
public static class AgenceDtoMapper
{
    public static AgenceDto ToDto(Agence agence)
    {
        bool aDesAvis = agence.NombreAvis > 0 && agence.Note is not null;

        return new AgenceDto
        {
            Id = agence.Id,
            Name = agence.Nom,
            Description = agence.Description,
            LogoUrl = agence.Logo,
            City = agence.Localite,
            Street = agence.Rue,
            Number = agence.Numero,
            PostalCode = agence.CodePostal,
            Region = agence.Region is { } region ? AgenceApiValues.RegionVersTexte(region) : null,
            Phone = agence.Telephone,
            Email = agence.Mail,
            Website = agence.SiteWeb,
            Bce = agence.Bce,
            IpiNumber = agence.NumeroIpi,
            OpeningHoursText = agence.Horaires,
            LegalForm = agence.FormeJuridique,
            FoundedYear = agence.AnneeFondation,
            Tags = agence.Tags.ToList(),
            Specifications = new AgenceSpecificationsDto
            {
                Zone = agence.Specifications.Zone,
                PropertyTypes = agence.Specifications.TypesBiens,
                TransactionPoles = agence.Specifications.PolesTransaction,
                Languages = agence.Specifications.Langues
                    .Select(langue => new AgenceLanguageDto
                    {
                        Code = langue.Code,
                        Native = langue.Maternelle ? true : null,
                    })
                    .ToList(),
            },
            Rating = aDesAvis ? agence.Note : null,
            ReviewCount = aDesAvis ? agence.NombreAvis : null,
            PropertyCount = agence.NombreBiens,
            RecentSoldProperties = agence.BiensVendusRecents.Count > 0
                ? agence.BiensVendusRecents.Select(ToSoldPropertyDto).ToList()
                : null,
            AvailableProperties = agence.BiensDisponibles.Count > 0
                ? agence.BiensDisponibles.Select(ToAvailablePropertyDto).ToList()
                : null,
            Team = agence.EquipePublique.Count > 0
                ? agence.EquipePublique.Select(ToTeamMemberDto).ToList()
                : null,
        };
    }

    private static AgenceSoldPropertyDto ToSoldPropertyDto(BienVenduAgence bien) => new()
    {
        Id = bien.Id,
        Title = bien.Titre,
        ImageUrl = bien.ImagePrincipale,
        PropertyType = bien.TypeBien,
        City = bien.Localite,
    };

    private static AgenceAvailablePropertyDto ToAvailablePropertyDto(BienDisponibleAgence bien) => new()
    {
        Id = bien.Id,
        Title = bien.Titre,
        ImageUrl = bien.ImagePrincipale,
        Price = bien.Prix,
        PropertyType = bien.TypeBien,
        TransactionType = string.Equals(bien.TypeTransaction, TypesTransactionBien.Location, StringComparison.OrdinalIgnoreCase)
            ? AgenceApiValues.TransactionLocation
            : AgenceApiValues.TransactionVente,
        City = bien.Localite,
        PostalCode = string.IsNullOrWhiteSpace(bien.CodePostal) ? null : bien.CodePostal.Trim(),
    };

    private static AgenceTeamMemberDto ToTeamMemberDto(MembrePublicAgence membre) => new()
    {
        Id = membre.Id,
        FirstName = membre.Prenom,
        LastName = membre.Nom,
        PhotoUrl = membre.Photo,
        Phone = membre.Telephone,
        IsManager = membre.EstGestionnaire ? true : null,
    };

    public static AgenceSearchResultDto ToDto(AgencePage page) => new()
    {
        Items = page.Agences.Select(ToDto).ToList(),
        Total = page.Total,
        Page = page.Page,
        PageCount = page.NombrePages,
    };
}
