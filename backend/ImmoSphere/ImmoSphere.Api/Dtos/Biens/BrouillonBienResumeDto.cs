namespace ImmoSphere.Api.Dtos.Biens;

public sealed record BrouillonBienResumeDto(
    int Id,
    string? Titre,
    int TypeBienId,
    string TypeBien,
    int TypeTransactionId,
    string TypeTransaction,
    decimal? Prix,
    string? Localite,
    string? ImagePrincipale
);
