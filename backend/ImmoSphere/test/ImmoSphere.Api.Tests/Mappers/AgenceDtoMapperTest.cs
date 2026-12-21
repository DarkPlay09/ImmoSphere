using System.Text.Json;
using ImmoSphere.Api.Dtos.Agences;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;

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
        Assert.IsFalse(json.Contains("availableProperties"), json);
        Assert.IsFalse(json.Contains("\"team\""), json);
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

    [TestMethod]
    public void AvailablePropertiesShouldExposePriceTypeTransactionAndCityWithoutExactStreet()
    {
        var agence = new Agence
        {
            Id = 1,
            Nom = "Immo Meuse",
            BiensDisponibles =
            [
                new BienDisponibleAgence(10, "Appartement lumineux", "/img/apt.jpg", 245_000m, "Appartement", TypesTransactionBien.Vente, "Liège", "4000"),
                new BienDisponibleAgence(11, "Studio étudiant", null, 650m, "Studio", TypesTransactionBien.Location, "Namur", null),
            ],
        };

        string json = JsonSerializer.Serialize(AgenceDtoMapper.ToDto(agence), Web);

        StringAssert.Contains(json, "\"availableProperties\"");
        StringAssert.Contains(json, "\"price\":245000");
        StringAssert.Contains(json, "\"transactionType\":\"sale\"");
        StringAssert.Contains(json, "\"transactionType\":\"rent\"");
        StringAssert.Contains(json, "\"propertyType\":\"Appartement\"");
        StringAssert.Contains(json, "\"postalCode\":\"4000\"");
        Assert.IsFalse(json.Contains("\"street\""), json);
    }

    [TestMethod]
    public void TeamShouldExposeOnlyPublicFieldsWithoutEmailOrPrivateProperties()
    {
        var agence = new Agence
        {
            Id = 1,
            Nom = "Immo Meuse",
            EquipePublique =
            [
                new MembrePublicAgence(7, "Noah", "Lambert", "/img/noah.jpg", "+32 4 220 58 70"),
                new MembrePublicAgence(8, "Claire", "Renard", null, null),
            ],
        };

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(AgenceDtoMapper.ToDto(agence), Web));
        var team = document.RootElement.GetProperty("team");
        Assert.AreEqual(2, team.GetArrayLength());

        var firstMemberProps = team[0].EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray();
        CollectionAssert.AreEqual(new[] { "firstName", "id", "lastName", "phone", "photoUrl" }, firstMemberProps);

        var secondMemberProps = team[1].EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray();
        CollectionAssert.AreEqual(new[] { "firstName", "id", "lastName" }, secondMemberProps);
    }

    [TestMethod]
    public void PublicProfileShouldExposeIpiHoursLegalFormAndManagerRole()
    {
        var agence = new Agence
        {
            Id = 2,
            Nom = "Immo Meuse",
            NumeroIpi = "IPI-501201",
            Horaires = "Lun-Ven 9h-18h",
            FormeJuridique = "SRL",
            EquipePublique = [new MembrePublicAgence(1, "Noah", "Lambert", null, null, EstGestionnaire: true)],
        };

        var dto = AgenceDtoMapper.ToDto(agence);
        Assert.AreEqual("IPI-501201", dto.IpiNumber);
        Assert.AreEqual("Lun-Ven 9h-18h", dto.OpeningHoursText);
        Assert.AreEqual("SRL", dto.LegalForm);
        Assert.AreEqual(true, dto.Team![0].IsManager);
    }
}
