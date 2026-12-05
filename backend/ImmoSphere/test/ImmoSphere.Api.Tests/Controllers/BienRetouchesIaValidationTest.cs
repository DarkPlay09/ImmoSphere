using ImmoSphere.Api.Controllers;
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
        Assert.AreEqual(valide, PromptEstValide(prompt));
    }

    [TestMethod]
    public void MvcAppliqueLaLimiteDe400Caracteres()
    {
        Assert.IsTrue(PromptEstValide(new string('a', 400)));
        Assert.IsFalse(PromptEstValide(new string('a', 401)));
    }

    private static bool PromptEstValide(string? prompt)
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
            .Validate(context, null, string.Empty, new LancerRetouchePhotoIaRequest(prompt!));
        return context.ModelState.IsValid;
    }
}
