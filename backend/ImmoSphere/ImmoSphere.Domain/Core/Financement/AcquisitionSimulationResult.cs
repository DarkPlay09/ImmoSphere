namespace ImmoSphere.Domain.Core.Financement;

public sealed record AcquisitionSimulationResult(
    decimal PurchasePrice,
    string Region,
    decimal RegistrationRate,
    decimal StandardRate,
    decimal TaxableAmount,
    decimal Allowance,
    decimal RegistrationFees,
    decimal StandardRegistrationFees,
    decimal TaxSavings,
    decimal Subtotal,
    DateOnly ReferenceDate,
    DateOnly RulesVerifiedUntil,
    IReadOnlyList<string> SourceUrls
);