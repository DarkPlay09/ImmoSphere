namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Période de la souscription de démonstration (UC26, US 26.7) : commencée depuis quelques jours et
/// d'une durée égale à celle de la formule, comme une vraie souscription (fin = début + durée).
/// </summary>
public static class SouscriptionDemoSeed
{
    /// <summary>Jours déjà écoulés depuis le début de la souscription de démonstration.</summary>
    public const int JoursDejaEcoules = 10;

    public static (DateOnly Debut, DateOnly Fin) Periode(DateOnly aujourdHui, int dureeJours)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dureeJours);

        var debut = aujourdHui.AddDays(-Math.Min(JoursDejaEcoules, dureeJours - 1));
        return (debut, debut.AddDays(dureeJours));
    }
}
