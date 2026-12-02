namespace ImmoSphere.Domain.Core.Bien;

public static class ReglesEtatCommercialBien
{
    public static IReadOnlyList<string> ObtenirEtatsAutorises(
        string? typeTransaction)
    {
        return typeTransaction switch
        {
            TypesTransactionBien.Vente
                or TypesTransactionBien.Viager =>
            [
                EtatsCommerciauxBien.Disponible,
                EtatsCommerciauxBien.SousOption,
                EtatsCommerciauxBien.Vendu
            ],

            TypesTransactionBien.Location =>
            [
                EtatsCommerciauxBien.Disponible,
                EtatsCommerciauxBien.SousOption,
                EtatsCommerciauxBien.Loue
            ],

            _ => []
        };
    }

    public static StatutChangementEtatBien VerifierChangement(
        string? typeTransaction,
        string? etatActuel,
        string? nouvelEtat,
        DateOnly? dateFinOption,
        DateOnly aujourdHui)
    {
        if (!EtatsCommerciauxBien.EstValide(nouvelEtat))
        {
            return StatutChangementEtatBien.EtatInvalide;
        }

        if (!TypesTransactionBien.EstValide(typeTransaction))
        {
            return StatutChangementEtatBien.TypeTransactionInvalide;
        }

        var etatsAutorises =
            ObtenirEtatsAutorises(typeTransaction);

        if (!etatsAutorises.Contains(nouvelEtat!))
        {
            return StatutChangementEtatBien.EtatIncompatible;
        }

        if (EtatsCommerciauxBien.Normaliser(etatActuel)
            == nouvelEtat)
        {
            return StatutChangementEtatBien.EtatIdentique;
        }

        if (nouvelEtat != EtatsCommerciauxBien.SousOption
            && dateFinOption is not null)
        {
            return StatutChangementEtatBien.DateFinOptionNonAutorisee;
        }

        if (dateFinOption is not null
            && dateFinOption.Value <= aujourdHui)
        {
            return StatutChangementEtatBien.DateFinOptionInvalide;
        }

        return StatutChangementEtatBien.Autorise;
    }

    public static bool NecessiteAnnulationRendezVous(
        string? nouvelEtat)
    {
        return EtatsCommerciauxBien.EstIndisponible(
            nouvelEtat);
    }

    public static bool NecessiteSuppressionDisponibilites(
        string? nouvelEtat)
    {
        return EtatsCommerciauxBien.EstIndisponible(
            nouvelEtat);
    }
}