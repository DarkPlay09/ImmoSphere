using System.Text.Json;
using ImmoSphere.Api.Mappers;
using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Api.Tests.Mappers;

[TestClass]
public sealed class BienResponseMapperVendeurTest
{
    [TestMethod]
    public void SellerShouldBeMappedWithOnlyPublicFields()
    {
        var bien = new Bien
        {
            Id = 2,
            InformationAnnexes = [],
            Annonceur = new AnnonceurBien
            {
                NomAffiche = "Noah L.",
                PhotoProfil = "/images/profils/noah.jpg",
                AgenceId = 1,
                NomAgence = "Immo Meuse (démo)",
            },
        };

        var dto = BienResponseMapper.ToDetailResponseDto(bien);

        Assert.IsNotNull(dto.Vendeur);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(dto.Vendeur, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        CollectionAssert.AreEqual(
            new[] { "nom", "photoProfil", "agenceId", "nomAgence" },
            json.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.AreEqual("Noah L.", dto.Vendeur.Nom);
        Assert.AreEqual(1, dto.Vendeur.AgenceId);
        Assert.AreEqual("Immo Meuse (démo)", dto.Vendeur.NomAgence);
    }

    [TestMethod]
    public void BienWithoutSellerShouldHaveNullSeller()
    {
        Assert.IsNull(BienResponseMapper.ToDetailResponseDto(new Bien { Id = 2, InformationAnnexes = [] }).Vendeur);
    }
}
