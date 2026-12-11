using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Biens;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class CommunesControllerTest
{
    [TestMethod]
    [DataRow("Liège", "4000", 50.63178, 5.59047)]
    [DataRow("Liege", null, 50.63178, 5.59047)]
    [DataRow("Luik", null, 50.63178, 5.59047)]
    [DataRow("Tervuren", null, 50.82162, 4.52434)]
    [DataRow("Slins", "4450", 50.71535, 5.54627)]
    [DataRow(null, "4450", 50.71535, 5.54627)]
    [DataRow("Saint-Nicolas", "4420", 50.63215, 5.52643)]
    [DataRow("Saint-Nicolas", "9100", 51.16472, 4.10853)]
    public void RenvoieLeRepereCommunal(string? localite, string? codePostal, double latitude, double longitude)
    {
        var resultat = new CommunesController().TrouverRepere(localite, codePostal);

        Assert.AreEqual(new PositionBienResponseDto(latitude, longitude), resultat.Value);
    }

    [TestMethod]
    [DataRow("Liège", "3080")]
    [DataRow("Ville inconnue", null)]
    [DataRow("Saint-Nicolas", null)]
    [DataRow(null, null)]
    public void RejetteUnRepereAbsent(string? localite, string? codePostal)
    {
        var resultat = new CommunesController().TrouverRepere(localite, codePostal);

        Assert.IsInstanceOfType<NotFoundResult>(resultat.Result);
    }
}
