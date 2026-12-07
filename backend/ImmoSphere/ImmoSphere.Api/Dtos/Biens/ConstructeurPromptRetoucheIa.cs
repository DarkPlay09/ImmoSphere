using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public static class ConstructeurPromptRetoucheIa
{
    private static readonly IReadOnlyDictionary<string, string> TypesPiece = new Dictionary<string, string>
    {
        ["salon"] = "salon",
        ["cuisine"] = "cuisine",
        ["chambre"] = "chambre",
        ["salle-de-bain"] = "salle de bain",
        ["bureau"] = "bureau"
    };

    private static readonly IReadOnlyDictionary<string, string> Styles = new Dictionary<string, string>
    {
        ["moderne"] = "moderne",
        ["scandinave"] = "scandinave",
        ["industriel"] = "industriel",
        ["minimaliste"] = "minimaliste",
        ["classique"] = "classique",
        ["contemporain"] = "contemporain"
    };

    public static IEnumerable<ValidationResult> Valider(LancerRetouchePhotoIaRequest demande)
    {
        switch (demande.Mode)
        {
            case null or "avance":
                if (string.IsNullOrWhiteSpace(demande.Prompt))
                {
                    yield return Erreur("Saisis un prompt de retouche.", nameof(demande.Prompt));
                }

                if (demande.Action is not null || demande.TypePiece is not null || demande.Style is not null
                    || demande.Cible is not null || demande.Remplacement is not null || demande.Couleur is not null
                    || demande.InstructionsSupplementaires is not null)
                {
                    yield return Erreur("Utilise le mode guidé pour envoyer des choix de retouche.", nameof(demande.Mode));
                }
                yield break;
            case "guide":
                break;
            default:
                yield return Erreur("Choisis le mode guide ou avance.", nameof(demande.Mode));
                yield break;
        }

        if (demande.Prompt is not null)
        {
            yield return Erreur("Le prompt libre est réservé au mode avancé.", nameof(demande.Prompt));
        }

        if (demande.Action is not ("amenager" or "supprimer" or "remplacer" or "recolorer" or "renover" or "ameliorer"))
        {
            yield return Erreur("Choisis une action de retouche valide.", nameof(demande.Action));
            yield break;
        }

        bool utiliserPieceEtStyle = demande.Action is "amenager" or "renover";
        foreach (var (champ, valeur, requis) in new[]
        {
            (nameof(demande.TypePiece), demande.TypePiece, utiliserPieceEtStyle),
            (nameof(demande.Style), demande.Style, utiliserPieceEtStyle),
            (nameof(demande.Cible), demande.Cible, demande.Action is "supprimer" or "remplacer" or "recolorer"),
            (nameof(demande.Remplacement), demande.Remplacement, demande.Action == "remplacer"),
            (nameof(demande.Couleur), demande.Couleur, demande.Action == "recolorer")
        })
        {
            if (requis && string.IsNullOrWhiteSpace(valeur))
            {
                yield return Erreur("Ce champ est requis pour l’action choisie.", champ);
            }
            else if (!requis && valeur is not null)
            {
                yield return Erreur("Ce champ ne s’applique pas à l’action choisie.", champ);
            }
        }

        if (utiliserPieceEtStyle && !string.IsNullOrWhiteSpace(demande.TypePiece)
            && !TypesPiece.ContainsKey(demande.TypePiece))
        {
            yield return Erreur("Choisis un type de pièce valide.", nameof(demande.TypePiece));
        }

        if (utiliserPieceEtStyle && !string.IsNullOrWhiteSpace(demande.Style) && !Styles.ContainsKey(demande.Style))
        {
            yield return Erreur("Choisis un style valide.", nameof(demande.Style));
        }
    }

    public static string Construire(LancerRetouchePhotoIaRequest demande)
    {
        if (demande.Mode is null or "avance")
        {
            return demande.Prompt!.Trim();
        }

        string consigne = demande.Action switch
        {
            "amenager" => $"Aménage la pièce ({TypesPiece[demande.TypePiece!]}) dans un style {Styles[demande.Style!]} avec des meubles et une décoration adaptés à ses dimensions.",
            "renover" => $"Rénove la décoration de la pièce ({TypesPiece[demande.TypePiece!]}) dans un style {Styles[demande.Style!]}. Actualise la peinture, les revêtements, les luminaires, les textiles et le mobilier.",
            "supprimer" => $"Supprime uniquement cet objet : {demande.Cible!.Trim()}. Reconstitue la zone masquée en suivant les textures et la perspective de la photo.",
            "remplacer" => $"Remplace uniquement « {demande.Cible!.Trim()} » par « {demande.Remplacement!.Trim()} ». Intègre le nouvel objet à la perspective et à l’éclairage existants.",
            "recolorer" => $"Applique uniquement la teinte « {demande.Couleur!.Trim()} » à « {demande.Cible!.Trim()} ». Conserve sa texture, les ombres et les reflets.",
            "ameliorer" => "Améliore uniquement la lumière, le contraste et la netteté. Conserve les objets, les matériaux et la décoration.",
            _ => throw new InvalidOperationException("Action de retouche invalide.")
        };

        return string.IsNullOrWhiteSpace(demande.InstructionsSupplementaires)
            ? consigne
            : $"{consigne}\nApplique ces précisions si elles sont compatibles avec l’action : {demande.InstructionsSupplementaires.Trim()}";
    }

    private static ValidationResult Erreur(string message, string champ) => new(message, [champ]);
}
