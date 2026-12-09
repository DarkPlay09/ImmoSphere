namespace ImmoSphere.Domain.Core.Notaries;

public record NotaryCaseContact(string Id, string FirstName, string LastName, string? AvatarUrl,
    string? Email, string? Phone)
{
    public string Name => $"{FirstName} {LastName}".Trim();
}

public record NotaryCaseAgency(string Id, string Name, string? LogoUrl, string? AgentName,
    string? Email, string? Phone, string? IpiNumber, string? Address);

public record NotaryCaseProperty(int Id, string Title, string? City, string? PostalCode, string? Address,
    string? ImageUrl, string? SecondaryImageUrl, decimal? Price, string? Peb, int? Floor,
    string Type, string Transaction, string? Condition, string? Availability, string? Description,
    decimal? LivingArea, int? Bedrooms, int? Bathrooms, int? Toilets, int? TotalFloors,
    decimal? TerraceArea, int? ConstructionYear, bool? Parking, bool? Garage,
    IReadOnlyList<string> Equipment, string? PublicListingId);

public record NotaryCaseDocument(string Id, string Name, string Category, string MimeType, long SizeInBytes);

public record NotaryCase(Guid Id, DateTime SubmittedAt, NotaryCaseContact Client, NotaryCaseContact? Owner,
    NotaryCaseContact Notary, NotaryCaseProperty Property, NotaryCaseAgency? Agency,
    IReadOnlyList<NotaryCaseDocument> Documents)
{
    public string Reference => Id.ToString();
    public string TransactionType => Property.Transaction switch
    {
        "Vente" => "purchase",
        "Location" => "rental",
        _ => "other"
    };
}

public record NotaryCaseFile(string Name, byte[] Content);
