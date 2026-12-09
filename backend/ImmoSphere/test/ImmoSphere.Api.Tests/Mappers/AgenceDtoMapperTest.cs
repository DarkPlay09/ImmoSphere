using System.Text.Json;
using ImmoSphere.Api.Dtos.Agences;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Tests.Mappers;

[TestClass]
public sealed class AgenceDtoMapperTest
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [TestMethod]
    public void FoundingYearShouldBeExposedWhenTheAgencyFilledItIn()
    {
        var agence = new Agence { Id = 1, Nom = "Immo Meuse", AnneeFondation = 2005 };

        AgenceDto dto = AgenceDtoMapper.ToDto(agence);

        Assert.AreEqual(2005, dto.FoundedYear);
        StringAssert.Contains(JsonSerializer.Serialize(dto, Web), "\"foundedYear\":2005");
    }

    [TestMethod]
    public void FoundingYearShouldBeOmittedFromTheJsonWhenItIsEmpty()
    {
        var agence = new Agence { Id = 1, Nom = "Immo Meuse", AnneeFondation = null };

        string json = JsonSerializer.Serialize(AgenceDtoMapper.ToDto(agence), Web);

        Assert.IsFalse(json.Contains("foundedYear"), json);
        Assert.IsFalse(json.Contains("recentSoldProperties"), json);
    }

    [TestMethod]
    public void RecentSoldPropertiesShouldExposeOnlyPhotoTitleTypeAndCityWithoutPriceOrAddress()
    {
        var agence = new Agence
        {
            Id = 1,
            Nom = "Immo Meuse",
            BiensVendusRecents =
            [
                new BienVenduAgence(42, "Maison de maître", "/images/maison.png", "Maison", "Liège"),
            ],
        };

        string json = JsonSerializer.Serialize(AgenceDtoMapper.ToDto(agence), Web);

        StringAssert.Contains(json, "\"recentSoldProperties\"");
        StringAssert.Contains(json, "\"title\":\"Maison de ma");
        StringAssert.Contains(json, "\"imageUrl\":\"/images/maison.png\"");
        StringAssert.Contains(json, "\"propertyType\":\"Maison\"");
        StringAssert.Contains(json, "\"city\":\"Li");
        Assert.IsFalse(json.Contains("\"price\""), json);
        Assert.IsFalse(json.Contains("\"street\""), json);
    }
}
