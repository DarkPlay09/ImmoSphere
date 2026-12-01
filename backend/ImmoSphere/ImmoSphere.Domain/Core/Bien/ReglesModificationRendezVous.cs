namespace ImmoSphere.Domain.Core.Bien;

public static class ReglesModificationRendezVous
{
    public static readonly TimeSpan DelaiMinimumAvantVisite = TimeSpan.FromHours(24);
    
    public static readonly TimeSpan DelaiMaximumReponse = TimeSpan.FromHours(48);

    public static StatutPropositionModification VerifierProposition(
        string? statutRendezVous,
        bool demandeEnCours,
        int ancienneDisponibiliteId,
        int nouvelleDisponibiliteId,
        DateTime ancienneDateHeureUtc,
        DateTime nouvelleDateHeureUtc,
        DateTime maintenantUtc)
    {
        if (statutRendezVous != StatutsRendezVous.Accepte)
        {
            return StatutPropositionModification
                .RendezVousNonConfirme;
        }

        if (demandeEnCours)
        {
            return StatutPropositionModification
                .DemandeDejaEnCours;
        }

        if (ancienneDateHeureUtc - maintenantUtc
            <= DelaiMinimumAvantVisite)
        {
            return StatutPropositionModification
                .DelaiModificationDepasse;
        }

        if (ancienneDisponibiliteId == nouvelleDisponibiliteId)
        {
            return StatutPropositionModification
                .CreneauIdentique;
        }

        if (nouvelleDateHeureUtc - maintenantUtc
            <= DelaiMinimumAvantVisite)
        {
            return StatutPropositionModification
                .NouveauCreneauTropProche;
        }

        return StatutPropositionModification.Autorisee;
    }
    
    public static DateTime CalculerExpiration(
        DateTime ancienneDateHeureUtc,
        DateTime nouvelleDateHeureUtc,
        DateTime maintenantUtc)
    {
        var expirationMaximale =
            maintenantUtc.Add(DelaiMaximumReponse);

        var limiteAncienneVisite =
            ancienneDateHeureUtc.Subtract(
                DelaiMinimumAvantVisite);

        var limiteNouvelleVisite =
            nouvelleDateHeureUtc.Subtract(
                DelaiMinimumAvantVisite);

        var expiration = expirationMaximale;

        if (limiteAncienneVisite < expiration)
        {
            expiration = limiteAncienneVisite;
        }

        if (limiteNouvelleVisite < expiration)
        {
            expiration = limiteNouvelleVisite;
        }

        if (expiration <= maintenantUtc)
        {
            throw new InvalidOperationException(
                "Le délai de réponse est insuffisant.");
        }

        return expiration;
    }

    public static bool EstExpiree(
        DemandeModificationRendezVous demande,
        DateTime maintenantUtc)
    {
        return demande.Statut
               == StatutDemandeModificationRendezVous.EnAttente
               && maintenantUtc >= demande.ExpireLeUtc;
    }
}