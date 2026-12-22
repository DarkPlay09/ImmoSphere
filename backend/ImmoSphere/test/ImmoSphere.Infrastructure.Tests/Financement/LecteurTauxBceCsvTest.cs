using ImmoSphere.Infrastructure.Financement;

namespace ImmoSphere.Infrastructure.Tests.Financement;

[TestClass]
public sealed class LecteurTauxBceCsvTest
{
    private const string Serie =
        "MIR.M.BE.B.A2C.P.R.A.2250.EUR.N";

    private static readonly DateTimeOffset DateRecuperation =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void LitCorrectementLeTauxEtLaPeriode()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            {Serie},2026-10,3.67
            """;

        var resultat = LecteurTauxBceCsv.Lire(
            csv,
            DateRecuperation);

        Assert.AreEqual(3.67m, resultat.TauxAnnuelPourcent);
        Assert.AreEqual(
            new DateOnly(2026, 10, 1),
            resultat.MoisReference);

        Assert.AreEqual(
            "Banque centrale européenne",
            resultat.Source);

        Assert.AreEqual(
            DateRecuperation,
            resultat.RecupereLe);

        Assert.AreEqual(
            10,
            resultat.FixationInitialeSuperieureAAnnees);
    }

    [TestMethod]
    public void AccepteLesChampsContenantDesVirgules()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE,TITLE
            {Serie},2026-10,3.67,"Belgium, house purchase"
            """;

        var resultat = LecteurTauxBceCsv.Lire(
            csv,
            DateRecuperation);

        Assert.AreEqual(3.67m, resultat.TauxAnnuelPourcent);
    }

    [TestMethod]
    public void AccepteUnOrdreDifferentDesColonnes()
    {
        var csv = $"""
            OBS_VALUE,KEY,TIME_PERIOD
            3.67,{Serie},2026-10
            """;

        var resultat = LecteurTauxBceCsv.Lire(
            csv,
            DateRecuperation);

        Assert.AreEqual(3.67m, resultat.TauxAnnuelPourcent);
    }

    [TestMethod]
    public void SelectionneLaPeriodeLaPlusRecente()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            {Serie},2026-09,3.50
            {Serie},2026-10,3.67
            {Serie},2026-08,3.45
            """;

        var resultat = LecteurTauxBceCsv.Lire(
            csv,
            DateRecuperation);

        Assert.AreEqual(3.67m, resultat.TauxAnnuelPourcent);

        Assert.AreEqual(
            new DateOnly(2026, 10, 1),
            resultat.MoisReference);
    }

    [TestMethod]
    public void IgnoreLesObservationsDuneAutreSerie()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            AUTRE.SERIE,2026-11,4.50
            {Serie},2026-10,3.67
            """;

        var resultat = LecteurTauxBceCsv.Lire(
            csv,
            DateRecuperation);

        Assert.AreEqual(3.67m, resultat.TauxAnnuelPourcent);
    }

    [TestMethod]
    public void RefuseUneReponseVide()
    {
        Assert.ThrowsExactly<InvalidDataException>(() =>
            LecteurTauxBceCsv.Lire(
                string.Empty,
                DateRecuperation));
    }

    [TestMethod]
    public void RefuseUneColonneManquante()
    {
        var csv = $"""
            KEY,TIME_PERIOD
            {Serie},2026-10
            """;

        Assert.ThrowsExactly<InvalidDataException>(() =>
            LecteurTauxBceCsv.Lire(
                csv,
                DateRecuperation));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("abc")]
    [DataRow("-3.67")]
    public void RefuseUnTauxInvalide(string taux)
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            {Serie},2026-10,{taux}
            """;

        Assert.ThrowsExactly<InvalidDataException>(() =>
            LecteurTauxBceCsv.Lire(
                csv,
                DateRecuperation));
    }

    [TestMethod]
    public void RefuseUnePeriodeInvalide()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            {Serie},2026-15,3.67
            """;

        Assert.ThrowsExactly<InvalidDataException>(() =>
            LecteurTauxBceCsv.Lire(
                csv,
                DateRecuperation));
    }

    [TestMethod]
    public void AccepteUnTauxNul()
    {
        var csv = $"""
            KEY,TIME_PERIOD,OBS_VALUE
            {Serie},2026-10,0
            """;

        var resultat = LecteurTauxBceCsv.Lire(
            csv,
            DateRecuperation);

        Assert.AreEqual(0m, resultat.TauxAnnuelPourcent);
    }
}