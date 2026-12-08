namespace ImmoSphere.Api.Dtos.Notaries;

public record NotaryAssociationRequestDto(string NotaryId, int BienId, string? Message);
