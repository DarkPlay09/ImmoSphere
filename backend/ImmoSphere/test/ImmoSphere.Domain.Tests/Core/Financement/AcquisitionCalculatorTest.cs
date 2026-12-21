
using ImmoSphere.Domain.Core.Financement;

namespace ImmoSphere.Domain.Tests.Core.Financement;

[TestClass]
public sealed class AcquisitionCalculatorTest
{
    private static readonly DateOnly ReferenceDate =
        new(2026, 12, 15);

    [TestMethod]
    [DataRow("wallonia", false, 37500)]
    [DataRow("wallonia", true, 9000)]
    [DataRow("brussels", false, 37500)]
    [DataRow("brussels", true, 12500)]
    [DataRow("flanders", false, 36000)]
    [DataRow("flanders", true, 6000)]
    public void ShouldCalculateRegistrationFees(
        string region,
        bool eligible,
        int expected)
    {
        var result = AcquisitionCalculator.Calculate(
            300000m,
            region,
            eligible,
            ReferenceDate);

        Assert.AreEqual((decimal)expected, result.RegistrationFees);
    }

    [TestMethod]
    public void ShouldApplyBrusselsAllowanceAtPriceLimit()
    {
        var result = AcquisitionCalculator.Calculate(
            600000m,
            "brussels",
            true,
            ReferenceDate);

        Assert.AreEqual(200000m, result.Allowance);
        Assert.AreEqual(50000m, result.RegistrationFees);
    }

    [TestMethod]
    public void ShouldNotApplyBrusselsAllowanceAbovePriceLimit()
    {
        var result = AcquisitionCalculator.Calculate(
            600001m,
            "brussels",
            true,
            ReferenceDate);

        Assert.AreEqual(0m, result.Allowance);
        Assert.AreEqual(75000.13m, result.RegistrationFees);
    }

    [TestMethod]
    public void ShouldNotReturnNegativeTaxableAmount()
    {
        var result = AcquisitionCalculator.Calculate(
            150000m,
            "brussels",
            true,
            ReferenceDate);

        Assert.AreEqual(0m, result.TaxableAmount);
        Assert.AreEqual(0m, result.RegistrationFees);
    }

    [TestMethod]
    public void ShouldCalculateTaxSavings()
    {
        var result = AcquisitionCalculator.Calculate(
            300000m,
            "wallonia",
            true,
            ReferenceDate);

        Assert.AreEqual(28500m, result.TaxSavings);
    }

    [TestMethod]
    public void ShouldCalculateSubtotal()
    {
        var result = AcquisitionCalculator.Calculate(
            300000m,
            "wallonia",
            true,
            ReferenceDate);

        Assert.AreEqual(309000m, result.Subtotal);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-100)]
    [DataRow(100000001)]
    public void ShouldRejectInvalidPurchasePrice(int price)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            AcquisitionCalculator.Calculate(
                price,
                "wallonia",
                true,
                ReferenceDate));
    }

    [TestMethod]
    public void ShouldRejectExcessivePricePrecision()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            AcquisitionCalculator.Calculate(
                300000.001m,
                "wallonia",
                true,
                ReferenceDate));
    }

    [TestMethod]
    public void ShouldRejectUnknownRegion()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            AcquisitionCalculator.Calculate(
                300000m,
                "unknown",
                false,
                ReferenceDate));
    }

    [TestMethod]
    public void ShouldRejectUnsupportedReferenceDate()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            AcquisitionCalculator.Calculate(
                300000m,
                "flanders",
                true,
                new DateOnly(2027, 1, 1)));
    }

    [TestMethod]
    public void ShouldReturnOfficialSources()
    {
        var result = AcquisitionCalculator.Calculate(
            300000m,
            "wallonia",
            true,
            ReferenceDate);

        Assert.IsTrue(result.SourceUrls.Count > 0);
        Assert.AreEqual(ReferenceDate, result.ReferenceDate);
        Assert.AreEqual(
            new DateOnly(2026, 12, 31),
            result.RulesVerifiedUntil);
    }
}
