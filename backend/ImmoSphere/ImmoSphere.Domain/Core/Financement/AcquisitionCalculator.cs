
namespace ImmoSphere.Domain.Core.Financement;

public static class AcquisitionCalculator
{
    private static readonly DateOnly SupportedFrom = new(2026, 1, 1);
    private static readonly DateOnly SupportedUntil = new(2026, 12, 31);

    private sealed record TaxRule(
        decimal StandardRate,
        decimal ReducedRate,
        decimal Allowance,
        decimal? AllowancePriceLimit,
        string[] SourceUrls
    );

    private static readonly IReadOnlyDictionary<string, TaxRule> Rules =
        new Dictionary<string, TaxRule>(StringComparer.Ordinal)
        {
            ["wallonia"] = new(
                0.125m,
                0.03m,
                0m,
                null,
                [
                    "https://finances.belgium.be/fr/particuliers/habitation/acheter-vendre/droits-enregistrement",
                    "https://www.wallonie.be/fr/actualites/reduction-des-droits-denregistrement-de-succession-et-de-donation"
                ]
            ),
            ["brussels"] = new(
                0.125m,
                0.125m,
                200000m,
                600000m,
                [
                    "https://be.brussels/fr/impots-financement/immobilier-comment-fonctionne-le-nouvel-abattement"
                ]
            ),
            ["flanders"] = new(
                0.12m,
                0.02m,
                0m,
                null,
                [
                    "https://www.vlaanderen.be/belastingen-en-begroting/vlaamse-belastingen/registratiebelasting/verkooprecht/tarieven-in-het-verkooprecht/algemeen-tarief-in-het-verkooprecht",
                    "https://www.vlaanderen.be/belastingen-en-begroting/vlaamse-belastingen/registratiebelasting/verkooprecht/tarieven-in-het-verkooprecht/verlaagd-tarief-in-het-verkooprecht-voor-de-aankoop-van-de-enige-eigen-woning"
                ]
            )
        };

    public static bool IsSupportedRegion(string? region)
    {
        return region is not null && Rules.ContainsKey(region);
    }

    public static bool IsSupportedDate(DateOnly date)
    {
        return date >= SupportedFrom && date <= SupportedUntil;
    }

    public static bool IsValidPrice(decimal purchasePrice)
    {
        return purchasePrice > 0m
            && purchasePrice <= 100000000m
            && decimal.Round(purchasePrice, 2) == purchasePrice;
    }

    public static AcquisitionSimulationResult Calculate(
        decimal purchasePrice,
        string region,
        bool eligibleForReducedRegime,
        DateOnly referenceDate)
    {
        if (!IsValidPrice(purchasePrice))
        {
            throw new ArgumentOutOfRangeException(nameof(purchasePrice));
        }

        if (!IsSupportedRegion(region))
        {
            throw new ArgumentException(
                "Région inconnue.",
                nameof(region));
        }

        if (!IsSupportedDate(referenceDate))
        {
            throw new ArgumentOutOfRangeException(nameof(referenceDate));
        }

        var rule = Rules[region];

        var registrationRate = eligibleForReducedRegime
            ? rule.ReducedRate
            : rule.StandardRate;

        var canApplyAllowance =
            eligibleForReducedRegime &&
            rule.Allowance > 0m &&
            (
                rule.AllowancePriceLimit is null ||
                purchasePrice <= rule.AllowancePriceLimit.Value
            );

        var allowance = canApplyAllowance
            ? Math.Min(purchasePrice, rule.Allowance)
            : 0m;

        var taxableAmount = RoundCurrency(
            purchasePrice - allowance);

        var registrationFees = RoundCurrency(
            taxableAmount * registrationRate);

        var standardRegistrationFees = RoundCurrency(
            purchasePrice * rule.StandardRate);

        return new AcquisitionSimulationResult(
            PurchasePrice: purchasePrice,
            Region: region,
            RegistrationRate: registrationRate,
            StandardRate: rule.StandardRate,
            TaxableAmount: taxableAmount,
            Allowance: allowance,
            RegistrationFees: registrationFees,
            StandardRegistrationFees: standardRegistrationFees,
            TaxSavings: RoundCurrency(
                standardRegistrationFees - registrationFees),
            Subtotal: RoundCurrency(
                purchasePrice + registrationFees),
            ReferenceDate: referenceDate,
            RulesVerifiedUntil: SupportedUntil,
            SourceUrls: Array.AsReadOnly(rule.SourceUrls)
        );
    }

    private static decimal RoundCurrency(decimal value)
    {
        return Math.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }
}
