namespace ImmoSphere.Domain.Repository;

public record BceCompany(string Status, IReadOnlyList<string> ActivityCodes);

public interface IBceRepository
{
    Task<BceCompany?> GetCompanyAsync(string bceNumber);
}
