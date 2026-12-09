namespace ImmoSphere.Domain.Core.Notaries;

public record NotaryAssociationRequestDetail(
    Guid Id, string Reference, string Status, string TransactionType, DateTime ReceivedAt,
    NotaryAssociationClientDetail Client, NotaryAssociationPropertyDetail Property,
    string? DeedTypeLabel, NotaryAssociationMessage? Message);

public record NotaryAssociationClientDetail(
    string Id, string FirstName, string LastName, string? AvatarUrl,
    string? Email, string? Phone, string? RoleLabel);

public record NotaryAssociationPropertyDetail(
    string Id, string Title, string City, string? PostalCode, string? LocationLabel,
    string? ImageUrl, decimal? Price, string Reference, string? Peb,
    int? Bedrooms, decimal? LivingArea, decimal? EnergyConsumption, NotaryAssociationAgency? Agency);

public record NotaryAssociationAgency(string Id, string Name, string? LogoUrl, string? AgentName, bool? Contacted);

public record NotaryAssociationMessage(string Content, DateTime SentAt);
