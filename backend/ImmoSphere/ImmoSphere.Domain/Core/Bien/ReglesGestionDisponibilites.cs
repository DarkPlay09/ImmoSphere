namespace ImmoSphere.Domain.Core.Bien;

public static class ReglesGestionDisponibilites
{
    public const int DureeMinimaleMinutes = 15;

    public const int DureeRecommandeeMinutes = 30;

    public const int DureeMaximaleMinutes = 120;

    public static bool EstAnnonceEligible(
        StatutAnnonce statutPublication)
    {
        return statutPublication is
            StatutAnnonce.Brouillon
            or StatutAnnonce.Publiee
            or StatutAnnonce.Retiree;
    }

    public static bool AutoriseAjout(
        StatutAnnonce statutPublication,
        string? etatCommercial)
    {
        return EstAnnonceEligible(statutPublication)
            && EtatsCommerciauxBien.AutoriseVisites(
                etatCommercial);
    }

    public static ResultatValidationDisponibilite VerifierPlageHoraire(
        DateOnly date,
        TimeOnly heureDebut,
        TimeOnly heureFin,
        DateTimeOffset maintenant)
    {
        if (heureFin <= heureDebut)
        {
            return new ResultatValidationDisponibilite(
                StatutGestionDisponibilite.PlageHoraireInvalide);
        }

        if (heureDebut.Ticks % TimeSpan.TicksPerMinute != 0
            || heureFin.Ticks % TimeSpan.TicksPerMinute != 0)
        {
            return new ResultatValidationDisponibilite(
                StatutGestionDisponibilite.PrecisionHoraireInvalide);
        }

        var dureeMinutes = (int)(
            heureFin.ToTimeSpan()
            - heureDebut.ToTimeSpan()
        ).TotalMinutes;

        if (dureeMinutes < DureeMinimaleMinutes
            || dureeMinutes > DureeMaximaleMinutes)
        {
            return new ResultatValidationDisponibilite(
                StatutGestionDisponibilite.DureeInvalide);
        }

        var debutUtc = HorairesVisite.ConvertirEnUtc(
            date,
            heureDebut);

        var finUtc = HorairesVisite.ConvertirEnUtc(
            date,
            heureFin);

        if (debutUtc is null || finUtc is null)
        {
            return new ResultatValidationDisponibilite(
                StatutGestionDisponibilite.HoraireLocalInvalide);
        }

        if (debutUtc.Value <= maintenant.UtcDateTime)
        {
            return new ResultatValidationDisponibilite(
                StatutGestionDisponibilite.CreneauPasse);
        }

        if (finUtc.Value <= debutUtc.Value
            || (finUtc.Value - debutUtc.Value).TotalMinutes
                != dureeMinutes)
        {
            return new ResultatValidationDisponibilite(
                StatutGestionDisponibilite.HoraireLocalInvalide);
        }

        var plage = new PlageHoraireVisite(
            date,
            heureDebut,
            heureFin,
            dureeMinutes,
            debutUtc.Value,
            finUtc.Value);

        return new ResultatValidationDisponibilite(
            StatutGestionDisponibilite.Autorise,
            plage);
    }

    public static bool Chevauche(
        PlageHoraireVisite nouvellePlage,
        DateTime debutExistantUtc,
        int? dureeExistanteMinutes)
    {
        return HorairesVisite.Chevauche(
            debutExistantUtc,
            dureeExistanteMinutes,
            nouvellePlage.DebutUtc,
            nouvellePlage.FinUtc);
    }

    public static StatutGestionDisponibilite VerifierModification(
        string? statutDisponibilite,
        DateOnly date,
        TimeOnly heure,
        DateTimeOffset maintenant)
    {
        if (statutDisponibilite != StatutsDisponibilite.Libre)
        {
            return StatutGestionDisponibilite.CreneauNonLibre;
        }

        var debutUtc = HorairesVisite.ConvertirEnUtc(
            date,
            heure);

        if (debutUtc is null)
        {
            return StatutGestionDisponibilite.HoraireLocalInvalide;
        }

        if (debutUtc.Value <= maintenant.UtcDateTime)
        {
            return StatutGestionDisponibilite.CreneauPasse;
        }

        return StatutGestionDisponibilite.Autorise;
    }
}