namespace ImmoSphere.Api.Dtos.Biens;

public sealed record ChangementEtatCommercialBienResponseDto(
    EtatCommercialBienResponseDto Bien,
    int NombreRendezVousAnnules,
    int NombreDisponibilitesSupprimees
);