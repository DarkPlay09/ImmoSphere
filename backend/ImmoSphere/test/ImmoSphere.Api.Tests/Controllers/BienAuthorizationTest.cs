using System.Reflection;
using ImmoSphere.Api.Controllers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class BienAuthorizationTest
{
    [TestMethod]
    public void DraftEndpointsShouldRequireAuthenticationWithoutRequiringARole()
    {
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.CreateDraftAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.GetMyDraftsAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.GetDraftAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.GetDraftCompletenessAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.UpdateDraftAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.DeleteDraftAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.DeleteListingAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.PublishAsync)));
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.WithdrawAsync)));

        AssertAuthenticatedWithoutRole(typeof(BienPhotosController));
        AssertAuthenticatedWithoutRole(typeof(BienMediasController));
        AssertAuthenticatedWithoutRole(
            Method<BienPrevisualisationController>(
                nameof(BienPrevisualisationController.GetAsync)));
    }

    [TestMethod]
    public void FavoritesEndpointShouldRequireAuthenticationWithoutRequiringARole()
    {
        AssertAuthenticatedWithoutRole(
            Method<BienController>(nameof(BienController.GetMyFavoritesAsync)));
    }

    [TestMethod]
    public void CommercialStatusEndpointsShouldRequireAuthenticationWithoutRequiringARole()
    {
        AssertAuthenticatedWithoutRole(typeof(EtatCommercialBienController));
    }

    private static MethodInfo Method<TController>(string name) =>
        typeof(TController).GetMethod(name)
        ?? throw new InvalidOperationException(
            $"La méthode {typeof(TController).Name}.{name} est introuvable.");

    private static void AssertAuthenticatedWithoutRole(MemberInfo member)
    {
        AuthorizeAttribute? authorize =
            member.GetCustomAttribute<AuthorizeAttribute>();

        Assert.IsNotNull(
            authorize,
            $"{member.Name} doit exiger une authentification.");
        Assert.AreEqual(
            JwtBearerDefaults.AuthenticationScheme,
            authorize.AuthenticationSchemes,
            $"{member.Name} doit utiliser le schéma d’authentification JWT.");
        Assert.IsTrue(
            string.IsNullOrWhiteSpace(authorize.Roles),
            $"{member.Name} ne doit exiger aucun rôle métier.");
    }
}
