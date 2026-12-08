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
    }
}
