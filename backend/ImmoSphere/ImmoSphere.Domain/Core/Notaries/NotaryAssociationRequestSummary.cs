namespace ImmoSphere.Domain.Core.Notaries;

public record NotaryAssociationRequestSummary(
    Guid Id,
    string Reference,
    string Status,
    string TransactionType,
    DateTime ReceivedAt,
    NotaryAssociationClient Client,
    NotaryAssociationProperty Property);

public record NotaryAssociationClient(
    string Id,
    string FirstName,
    string LastName,
    string? AvatarUrl);

public record NotaryAssociationProperty(
    string Id,
    string Title,
    string City,
    string? PostalCode,
    string? LocationLabel,
    string? ImageUrl,
    decimal? Price,
    string Reference,
    string? Peb);
