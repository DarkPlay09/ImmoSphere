namespace ImmoSphere.Api.Dtos.Financement;

public sealed record MortgageReferenceRateDto(
    decimal AnnualRatePercent,
    string ReferenceMonth,
    string Source,
    string SourceUrl,
    DateTimeOffset RetrievedAt,
    int InitialFixationOverYears,
    bool RefreshUnavailable
);