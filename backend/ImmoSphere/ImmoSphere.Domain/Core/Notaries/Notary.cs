namespace ImmoSphere.Domain.Core.Notaries;

public class Notary
{
    public string Id { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Province { get; init; } = string.Empty;
    public IReadOnlyList<string> Languages { get; init; } = Array.Empty<string>();
    public string Email { get; init; } = string.Empty;
}
