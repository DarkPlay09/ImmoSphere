using System.Text.RegularExpressions;
using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Repository;

namespace ImmoSphere.Domain.Services.Auth;

public class BceVerificationService(IBceRepository repository)
{
    public async Task<string> VerifyNotaryAsync(string? bceNumber)
    {
        var number = (bceNumber ?? string.Empty).Trim();
        if (number.StartsWith("BE", StringComparison.OrdinalIgnoreCase))
            number = number[2..];
        number = number.Replace(".", "").Replace(" ", "");

        if (!Regex.IsMatch(number, @"\A[01][0-9]{9}\z") ||
            97 - long.Parse(number[..8]) % 97 != int.Parse(number[8..]))
            throw new RegisterException.InvalidBceException("Numéro BCE invalide.");

        var company = await repository.GetCompanyAsync(number);
        if (company == null || company.Status != "AC" ||
            !company.ActivityCodes.Any(code => code.Replace(".", "") == "69102"))
            throw new RegisterException.InvalidBceException("Le numéro BCE ne correspond pas à une entreprise notariale active.");

        return number;
    }
}
