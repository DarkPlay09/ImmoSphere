namespace ImmoSphere.Domain.Core.Bien;

public sealed record EtatCommercialBienResume
(
    int BienId,
    string TitreBien,
    string? TypeTransaction,
    string? EtatActuel,
    DateOnly? DateFinOption,
    DateTime? ModifieLeUtc,
    IReadOnlyList<string> EtatsAutorises,
    int NombreRendezVousAVenir);
    