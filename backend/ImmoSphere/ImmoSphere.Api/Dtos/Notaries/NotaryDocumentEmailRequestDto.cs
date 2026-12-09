namespace ImmoSphere.Api.Dtos.Notaries;

public record NotaryDocumentEmailRequestDto(string[]? DocumentIds, string[]? Recipients,
    string? Subject, string? Message);
