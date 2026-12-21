namespace ImmoSphere.Domain.Core.Bien;

public sealed record ConsultationBien(
    int BienId,
    DateTime ConsulteLeUtc
);