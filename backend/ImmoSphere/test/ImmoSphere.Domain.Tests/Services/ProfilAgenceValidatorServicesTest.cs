using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class ProfilAgenceValidatorServicesTest
{
    [TestMethod]
    public void NormaliserAcceptsUpToTenCatalogueServices()
    {
        var tenServices = ReferentielGestionAgence.Services.Take(10).ToList();
        var saisie = new ModificationProfilAgence
        {
            Nom = "Immo Meuse",
            Services = tenServices,
        };

        var result = ProfilAgenceValidator.Normaliser(saisie, 2026);

        Assert.AreEqual(10, result.Services.Count);
    }

    [TestMethod]
    public void NormaliserRejectsMoreThanTenServices()
    {
        var elevenServices = ReferentielGestionAgence.Services.Take(11).ToList();
        var saisie = new ModificationProfilAgence
        {
            Nom = "Immo Meuse",
            Services = elevenServices,
        };

        var ex = Assert.ThrowsExactly<ProfilAgenceInvalideException>(
            () => ProfilAgenceValidator.Normaliser(saisie, 2026));

        Assert.AreEqual(RegleProfilAgence.TropDeServices, ex.Regle);
    }

    [TestMethod]
    public void NormaliserRejectsUnknownServiceCode()
    {
        var saisie = new ModificationProfilAgence
        {
            Nom = "Immo Meuse",
            Services = ["VENTE", "SERVICE_INCONNU"],
        };

        var ex = Assert.ThrowsExactly<ProfilAgenceInvalideException>(
            () => ProfilAgenceValidator.Normaliser(saisie, 2026));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, ex.Regle);
    }
}
