namespace ImmoSphere.Domain.Core.Notaries;

public class Notary
{
    public string Id { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Province { get; init; } = string.Empty;
    public IReadOnlyList<string> Languages { get; init; } = Array.Empty<string>();
    public string Email { get; init; } = string.Empty;
    public string? Street { get; init; }
    public string? Number { get; init; }
    public string? Box { get; init; }
    public string? PostalCode { get; init; }
    public string? City { get; init; }
    public bool IsVerified { get; init; }
    public bool IsIdentityVerified { get; init; }
    public bool IsBceValidated { get; init; }
    public string? Description { get; init; }
}
