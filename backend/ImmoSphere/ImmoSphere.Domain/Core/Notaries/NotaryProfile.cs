namespace ImmoSphere.Domain.Core.Notaries;

public record NotaryProfile(int ProvinceId, string Street, string Number, string? Box,
    string PostalCode, string City, string? Description, IReadOnlyList<string> Languages);

public record NotaryProfileState(NotaryProfile Profile, bool IsVerified, Guid? VerificationRequestId);

public record NotaryProvince(int Id, string Name);

public record NotaryVerificationRequest(Guid RequestId, int NotaryId, string FullName,
    string Email, string? PhoneNumber, string Province, NotaryProfile Profile);
