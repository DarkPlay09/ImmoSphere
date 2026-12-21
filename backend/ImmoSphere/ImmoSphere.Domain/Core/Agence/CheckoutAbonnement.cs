namespace ImmoSphere.Domain.Core.Agence;

public sealed record CheckoutAbonnement(
    string IdentityUserId, bool Agence, int CompteId, FormuleAbonnement Formule,
    int? SouscriptionId, DateOnly? DateFinInitiale);
