using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Tests.Core.Bien;

[TestClass]
public sealed class ClassePerformanceEnergetiqueTest
{
    [TestMethod]
    [DataRow("wallonia", 172d, "C")]
    [DataRow("brussels", 40d, "A-")]
    [DataRow("flanders", 172d, "B")]
    [DataRow("wallonia", -1d, "A++")]
    [DataRow("flanders", 501d, "F")]
    public void CalculeLaClasseSelonLeBaremeRegional(
        string region,
        double consommation,
        string classeAttendue)
    {
        Assert.AreEqual(
            classeAttendue,
            ClassePerformanceEnergetique.Calculer(region, consommation, "D"));
    }

    [TestMethod]
    [DataRow("3600", 172d, "B")]
    [DataRow("1000", 40d, "A-")]
    [DataRow("4000", 172d, "C")]
    public void DeduitLaRegionDuCodePostal(
        string codePostal,
        double consommation,
        string classeAttendue)
    {
        Assert.AreEqual(
            classeAttendue,
            ClassePerformanceEnergetique.Calculer(null, consommation, "D", codePostal));
    }
}
