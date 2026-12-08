using ImmoSphere.Infrastructure.Persistence.Seeders;

namespace ImmoSphere.Infrastructure.Tests.Seeders;

[TestClass]
public sealed class SouscriptionDemoSeedTest
{
    private static readonly DateOnly AujourdHui = new(2026, 12, 7);

    [TestMethod]
    public void PeriodShouldLastExactlyThePlanDuration()
    {
        var (debut, fin) = SouscriptionDemoSeed.Periode(AujourdHui, 30);

        Assert.AreEqual(new DateOnly(2026, 11, 27), debut);
        Assert.AreEqual(new DateOnly(2026, 12, 27), fin);
        Assert.AreEqual(30, fin.DayNumber - debut.DayNumber);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(5)]
    [DataRow(365)]
    public void PeriodShouldStillBeActiveTodayWhateverTheDuration(int dureeJours)
    {
        var (debut, fin) = SouscriptionDemoSeed.Periode(AujourdHui, dureeJours);

        Assert.IsTrue(debut <= AujourdHui);
        Assert.IsTrue(fin > AujourdHui);
        Assert.AreEqual(dureeJours, fin.DayNumber - debut.DayNumber);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-30)]
    public void PeriodShouldRejectANonPositiveDuration(int dureeJours)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => SouscriptionDemoSeed.Periode(AujourdHui, dureeJours));
    }
}
