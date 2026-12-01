using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Domain.Tests.Core.Avis;

[TestClass]
public sealed class NoteMoyenneTest
{
    [TestMethod]
    public void ArrondirShouldKeepOneDecimal()
    {
        Assert.AreEqual(4.7, NoteMoyenne.Arrondir(14 / 3.0));
    }

    [TestMethod]
    public void ArrondirShouldKeepWholeAverage()
    {
        Assert.AreEqual(4.0, NoteMoyenne.Arrondir(4.0));
    }

    [TestMethod]
    public void ArrondirShouldRoundMidpointToEvenLikeAgencyList()
    {
        // Règle historique de la liste des agences (UC37) : 4,25 → 4,2 et 3,75 → 3,8.
        Assert.AreEqual(4.2, NoteMoyenne.Arrondir(4.25));
        Assert.AreEqual(3.8, NoteMoyenne.Arrondir(3.75));
    }

    [TestMethod]
    public void ArrondirShouldReturnNullWithoutAverage()
    {
        Assert.IsNull(NoteMoyenne.Arrondir(null));
    }
}
