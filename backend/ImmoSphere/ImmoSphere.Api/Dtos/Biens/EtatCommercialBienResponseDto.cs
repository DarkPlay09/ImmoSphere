namespace ImmoSphere.Api.Dtos.Biens;

public sealed record EtatCommercialBienResponseDto(
    int BienId,
    string TitreBien,
    string? TypeTransaction,
    string? EtatActuel,
    DateOnly? DateFinOption,
    DateTime? ModifieLeUtc,
    IReadOnlyList<string> EtatsAutorises,
    int NombreRendezVousAVenir
);