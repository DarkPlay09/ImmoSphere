namespace ImmoSphere.Domain.Core.Notaries;

public record NotaryAssociationReceipt(
    Guid RequestId,
    string NotaryId,
    string FileId,
    string NotaryName,
    string? OfficeName,
    string FileTitle,
    string? FileLocation,
    DateTime SubmittedAtUtc,
    string Status);
