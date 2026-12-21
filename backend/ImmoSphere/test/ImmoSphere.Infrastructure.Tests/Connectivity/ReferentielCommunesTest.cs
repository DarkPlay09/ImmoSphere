using ImmoSphere.Infrastructure.Connectivity;

namespace ImmoSphere.Infrastructure.Tests.Connectivity;

[TestClass]
public sealed class ReferentielCommunesTest
{
    [TestMethod]
    [DataRow("Antwerpen", "2000", "Anvers")]
    [DataRow("Bruxelles", "1000", "Bruxelles-Capitale")]
    [DataRow("Leuven", "3000", "Brabant flamand")]
    [DataRow("Wavre", "1300", "Brabant wallon")]
    [DataRow("Brugge", "8000", "Flandre-Occidentale")]
    [DataRow("Gent", "9000", "Flandre-Orientale")]
    [DataRow("Mons", "7000", "Hainaut")]
    [DataRow("Liège", "4000", "Liège")]
    [DataRow("Genk", "3600", "Limbourg")]
    [DataRow("Arlon", "6700", "Luxembourg")]
    [DataRow("Namur", "5000", "Namur")]
    public void TrouveLaProvinceDepuisLaCommuneEtLeCodePostal(
        string commune,
        string codePostal,
        string province)
    {
        Assert.AreEqual(province, ReferentielCommunes.TrouverProvince(null, commune, codePostal));
    }
}
