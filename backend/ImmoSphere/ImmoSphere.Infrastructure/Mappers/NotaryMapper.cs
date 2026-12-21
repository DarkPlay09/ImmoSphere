using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;

namespace ImmoSphere.Infrastructure.Mappers;

internal static class NotaryMapper
{
    public static Notary ToDomain(NotaryEntity entity) => new()
    {
        Id = entity.User.IdentityUserId,
        FullName = $"{entity.User.Prenom} {entity.User.Nom}".Trim(),
        Province = entity.Province?.Libelle ?? "",
        Languages = entity.Languages.Select(l => l.Code).OrderBy(l => l, StringComparer.Ordinal).ToArray(),
        Email = entity.User.IdentityUser.Email!,
        Phone = string.IsNullOrWhiteSpace(entity.User.Telephone) ? null : entity.User.Telephone.Trim(),
        ImageUrl = string.IsNullOrWhiteSpace(entity.User.PhotoProfil) ? null : entity.User.PhotoProfil.Trim(),
        BceNumber = string.IsNullOrWhiteSpace(entity.User.NotaryBceNumber) ? null : entity.User.NotaryBceNumber.Trim(),
        Street = entity.Street,
        Number = entity.Number,
        Box = entity.Box,
        PostalCode = entity.PostalCode,
        City = entity.City,
        IsVerified = entity.IsVerified,
        IsIdentityVerified = entity.IsVerified && entity.User.NotaryBceNumber == null,
        IsBceValidated = entity.User.NotaryBceNumber != null,
        Description = entity.Description,
        Reviews = entity.User.AvisRecus
            .Where(a => a.NbEtoiles >= 1 && a.NbEtoiles <= 5)
            .OrderByDescending(a => a.DatePublication)
            .ThenByDescending(a => a.Id)
            .Select(a => AvisMapper.AvisToDomain(new AvisLigne
            {
                Id = a.Id,
                Note = a.NbEtoiles!.Value,
                Libelle = a.Libelle,
                DatePublication = a.DatePublication,
                PrenomAuteur = a.Auteur?.Prenom,
                NomAuteur = a.Auteur?.Nom
            }))
            .ToList()
    };
}
