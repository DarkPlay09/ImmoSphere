using System.Text.Json;
using ImmoSphere.Api.Dtos.Biens;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class BienRetouchesIaValidationTest
{
    [TestMethod]
    [DataRow("Ajoute un canapé.", true)]
    [DataRow("", false)]
    [DataRow("   ", false)]
    [DataRow(null, false)]
    public void MvcValideLePrompt(string? prompt, bool valide)
    {
        Assert.AreEqual(valide, DemandeEstValide(new LancerRetouchePhotoIaRequest { Prompt = prompt }));
    }

    [TestMethod]
    public void MvcAppliqueLaLimiteDe400Caracteres()
    {
        Assert.IsTrue(DemandeEstValide(new LancerRetouchePhotoIaRequest { Prompt = new string('a', 400) }));
        Assert.IsFalse(DemandeEstValide(new LancerRetouchePhotoIaRequest { Prompt = new string('a', 401) }));
    }

    [TestMethod]
    [DataRow("""{"prompt":"Ajoute un canapé."}""", "Ajoute un canapé.")]
    [DataRow("""{"mode":"avance","prompt":" Ajoute un canapé. "}""", "Ajoute un canapé.")]
    [DataRow("""{"mode":"guide","action":"amenager","typePiece":"salle-de-bain","style":"moderne"}""", "(salle de bain) dans un style moderne")]
    [DataRow("""{"mode":"guide","action":"renover","typePiece":"salon","style":"scandinave","instructionsSupplementaires":"Ajoute une plante."}""", "(salon) dans un style scandinave")]
    [DataRow("""{"mode":"guide","action":"supprimer","cible":"le tapis"}""", "Supprime uniquement cet objet : le tapis")]
    [DataRow("""{"mode":"guide","action":"remplacer","cible":"la table","remplacement":"une table ronde"}""", "« la table » par « une table ronde »")]
    [DataRow("""{"mode":"guide","action":"recolorer","cible":"ce mur","couleur":"vert sauge"}""", "« vert sauge » à « ce mur »")]
    [DataRow("""{"mode":"guide","action":"ameliorer"}""", "la lumière, le contraste et la netteté")]
    public void LesModesValidesProduisentLePromptAttendu(string json, string texteAttendu)
    {
        LancerRetouchePhotoIaRequest demande = LireJson(json);

        Assert.IsTrue(DemandeEstValide(demande));
        string prompt = ConstructeurPromptRetoucheIa.Construire(demande);
        StringAssert.Contains(prompt, texteAttendu);
        if (demande.InstructionsSupplementaires is { } instructions)
        {
            StringAssert.Contains(prompt, instructions);
        }
    }

    [TestMethod]
    [DataRow("""{"mode":"autre","prompt":"Bonjour"}""")]
    [DataRow("""{"mode":"guide","action":"agrandir"}""")]
    [DataRow("""{"mode":"guide","action":"amenager","typePiece":"salon"}""")]
    [DataRow("""{"mode":"guide","action":"renover","typePiece":"salon","style":"inconnu"}""")]
    [DataRow("""{"mode":"guide","action":"remplacer","cible":"la table"}""")]
    [DataRow("""{"mode":"guide","action":"supprimer","cible":"  "}""")]
    [DataRow("""{"mode":"guide","action":"recolorer","couleur":"blanc"}""")]
    [DataRow("""{"mode":"guide","action":"ameliorer","style":"moderne"}""")]
    [DataRow("""{"mode":"guide","action":"ameliorer","prompt":"Ajoute un meuble"}""")]
    [DataRow("""{"mode":"avance","prompt":"Ajoute un canapé.","action":"amenager"}""")]
    public void MvcRefuseLesChoixIncompletsOuIncompatibles(string json)
    {
        Assert.IsFalse(DemandeEstValide(LireJson(json)));
    }

    private static LancerRetouchePhotoIaRequest LireJson(string json) =>
        JsonSerializer.Deserialize<LancerRetouchePhotoIaRequest>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    private static bool DemandeEstValide(LancerRetouchePhotoIaRequest demande)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        var context = new ActionContext(
            new DefaultHttpContext { RequestServices = scope.ServiceProvider },
            new RouteData(),
            new ActionDescriptor());

        scope.ServiceProvider.GetRequiredService<IObjectModelValidator>()
            .Validate(context, null, string.Empty, demande);
        return context.ModelState.IsValid;
    }
}
