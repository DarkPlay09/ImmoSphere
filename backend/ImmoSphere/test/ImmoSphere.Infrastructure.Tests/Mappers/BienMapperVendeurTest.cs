using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;

namespace ImmoSphere.Infrastructure.Tests.Mappers;

/// <summary>Vendeur du bien pour la carte « Agent du bien » : seulement des informations publiques.</summary>
[TestClass]
public sealed class BienMapperVendeurTest
{
    [TestMethod]
    public void SellerOfAnAgencyShouldExposeShortNameAndAgency()
    {
        var annonceur = Annonceur(agence: new AgenceEntity { Id = 1, Nom = "Immo Meuse (démo)" });

        AnnonceurBien vendeur = BienMapper.BienToDomain(Bien(annonceur)).Annonceur!;

        Assert.AreEqual("Noah L.", vendeur.NomAffiche);
        Assert.AreEqual(1, vendeur.AgenceId);
        Assert.AreEqual("Immo Meuse (démo)", vendeur.NomAgence);
        Assert.IsNull(vendeur.PhotoProfil);
    }

    [TestMethod]
    public void PrivateSellerShouldHaveNoAgency()
    {
        AnnonceurBien vendeur = BienMapper.BienToDomain(Bien(Annonceur(agence: null))).Annonceur!;

        Assert.IsNull(vendeur.AgenceId);
        Assert.IsNull(vendeur.NomAgence);
    }

    [TestMethod]
    [DataRow(null, null)]
    [DataRow("   ", null)]
    [DataRow(" /images/profils/noah.jpg ", "/images/profils/noah.jpg")]
    public void PhotoShouldBeTrimmedOrNullWhenMissing(string? photo, string? expected)
    {
        var annonceur = Annonceur(agence: null);
        annonceur.PhotoProfil = photo;

        Assert.AreEqual(expected, BienMapper.BienToDomain(Bien(annonceur)).Annonceur!.PhotoProfil);
    }

    [TestMethod]
    public void BienWithoutLoadedSellerShouldHaveNoSeller()
    {
        Assert.IsNull(BienMapper.BienToDomain(Bien(annonceur: null)).Annonceur);
    }

    private static UtilisateurEntity Annonceur(AgenceEntity? agence) => new()
    {
        Id = 8,
        Prenom = "Noah",
        Nom = "Lambert",
        IdentityUserId = "identity-8",
        IdentityUser = new ApplicationUser { Email = "noah.lambert@example.test" },
        Telephone = "+32 470 00 00 00",
        AgenceId = agence?.Id,
        Agence = agence,
    };

    private static BienEntity Bien(UtilisateurEntity? annonceur) => new()
    {
        Id = 2,
        Titre = "Maison",
        Localite = "Liège",
        Annonceur = annonceur!,
    };
}
