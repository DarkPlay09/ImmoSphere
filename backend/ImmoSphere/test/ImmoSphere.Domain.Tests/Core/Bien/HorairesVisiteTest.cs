using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Tests.Core.Bien;

[TestClass]
public sealed class HorairesVisiteTest
{
    [TestMethod]
    public void WinterTimeShouldBeConvertedToUtc()
    {
        var result = HorairesVisite.ConvertirEnUtc(
            new DateOnly(2026, 12, 4),
            new TimeOnly(14, 0));

        Assert.AreEqual<DateTime?>(
            new DateTime(2026, 12, 4, 13, 0, 0, DateTimeKind.Utc),
            result);
    }

    [TestMethod]
    public void SummerTimeShouldBeConvertedToUtc()
    {
        var result = HorairesVisite.ConvertirEnUtc(
            new DateOnly(2026, 7, 4),
            new TimeOnly(14, 0));

        Assert.AreEqual<DateTime?>(
            new DateTime(2026, 7, 4, 12, 0, 0, DateTimeKind.Utc),
            result);
    }

    [TestMethod]
    public void LocalDateShouldUseBelgianTimezone()
    {
        var instant = new DateTimeOffset(
            2026, 12, 4, 23, 30, 0, TimeSpan.Zero);

        Assert.AreEqual(
            new DateOnly(2026, 12, 5),
            HorairesVisite.GetDateLocale(instant));
    }

    [TestMethod]
    public void InvalidDaylightSavingTimeShouldBeRejected()
    {
        var result = HorairesVisite.ConvertirEnUtc(
            new DateOnly(2026, 3, 29),
            new TimeOnly(2, 30));

        Assert.IsNull(result);
    }

    [TestMethod]
    public void AmbiguousDaylightSavingTimeShouldBeRejected()
    {
        var result = HorairesVisite.ConvertirEnUtc(
            new DateOnly(2026, 10, 25),
            new TimeOnly(2, 30));

        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow(-60, 30, false)]
    [DataRow(-30, 30, false)]
    [DataRow(-15, 30, true)]
    [DataRow(0, 30, true)]
    [DataRow(30, 45, true)]
    [DataRow(60, 30, false)]
    [DataRow(90, 30, false)]
    public void ShouldDetectOverlappingAppointments(
        int offsetMinutes,
        int dureeMinutes,
        bool expected)
    {
        var debutExistant = new DateTime(
            2026, 12, 4, 14, 0, 0, DateTimeKind.Utc);

        var debutNouveau =
            debutExistant.AddMinutes(offsetMinutes);

        var finNouveau =
            debutNouveau.AddMinutes(dureeMinutes);

        var result = HorairesVisite.Chevauche(
            debutExistant,
            60,
            debutNouveau,
            finNouveau);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void UnknownDurationShouldBeHandledConservatively()
    {
        var debutExistant = new DateTime(
            2026, 12, 4, 14, 0, 0, DateTimeKind.Utc);

        Assert.IsTrue(HorairesVisite.Chevauche(
            debutExistant,
            null,
            debutExistant.AddMinutes(30),
            debutExistant.AddMinutes(60)));
    }
}