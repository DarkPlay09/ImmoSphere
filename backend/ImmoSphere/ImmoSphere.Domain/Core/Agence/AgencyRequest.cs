using System.Text.RegularExpressions;

namespace ImmoSphere.Domain.Core.Agence;

public sealed record AgencyRequest(
    string Name, string Bce, string Street, string Number, string PostalCode, string City,
    string Email, string Phone, IReadOnlyList<AgencyProof> Proofs)
{
    public static string? NormalizeBce(string value)
    {
        var digits = value.Trim().ToUpperInvariant().Replace(".", "").Replace(" ", "");
        if (digits.StartsWith("BE")) digits = digits[2..];

        return Regex.IsMatch(digits, @"\A[01][0-9]{9}\z") &&
               97 - int.Parse(digits[..8]) % 97 == int.Parse(digits[8..])
            ? digits
            : null;
    }
}

public sealed record AgencyProof(string FileName, string ContentType, byte[] Content)
{
    public const int MaxSize = 5 * 1024 * 1024;
    public const int MaxCount = 3;

    public static string? DetectType(string name, ReadOnlySpan<byte> content)
    {
        if (content.Length is 0 or > MaxSize) return null;

        return Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" when content.StartsWith("%PDF-"u8) && content.LastIndexOf("%%EOF"u8) > 0
                => "application/pdf",
            ".png" when content.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                        && content.EndsWith(new byte[] { 73, 69, 78, 68, 174, 66, 96, 130 })
                => "image/png",
            ".jpg" or ".jpeg" when content is [255, 216, 255, .., 255, 217] => "image/jpeg",
            _ => null
        };
    }
}

public sealed record AgencyRequestStatus(string? Agency = null, int? Reference = null,
    DateTime? SentAt = null, bool DuplicateBce = false, bool? EmailSent = null);
