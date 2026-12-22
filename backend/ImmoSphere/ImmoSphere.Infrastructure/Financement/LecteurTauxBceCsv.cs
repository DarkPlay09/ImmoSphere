using System.Globalization;
using ImmoSphere.Domain.Core.Financement;
using Microsoft.VisualBasic.FileIO;

namespace ImmoSphere.Infrastructure.Financement;

public static class LecteurTauxBceCsv
{
    private const string CleSerie =
        "MIR.M.BE.B.A2C.P.R.A.2250.EUR.N";

    private const string Source =
        "Banque centrale européenne";

    private static readonly Uri UrlSource = new(
        "https://data.ecb.europa.eu/data/datasets/MIR/" + CleSerie);

    public static TauxHypothecaireReference Lire(
        string contenu,
        DateTimeOffset recupereLe)
    {
        if (string.IsNullOrWhiteSpace(contenu))
        {
            throw new InvalidDataException(
                "La réponse CSV de la BCE est vide.");
        }

        using var reader = new StringReader(contenu.TrimStart('\uFEFF'));
        using var parser = new TextFieldParser(reader);

        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = true;

        var entetes = parser.ReadFields()
            ?? throw new InvalidDataException(
                "Les en-têtes du CSV sont indisponibles.");

        var indexSerie = TrouverColonne(entetes, "KEY");
        var indexPeriode = TrouverColonne(entetes, "TIME_PERIOD");
        var indexTaux = TrouverColonne(entetes, "OBS_VALUE");

        TauxHypothecaireReference? dernierTaux = null;

        while (!parser.EndOfData)
        {
            var ligne = parser.ReadFields();

            if (ligne is null || ligne.Length != entetes.Length)
            {
                throw new InvalidDataException(
                    "Une ligne du CSV est invalide.");
            }

            if (ligne[indexSerie] != CleSerie)
            {
                continue;
            }

            var periodeValide = DateOnly.TryParseExact(
                ligne[indexPeriode] + "-01",
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var moisReference);

            var tauxValide = decimal.TryParse(
                ligne[indexTaux],
                NumberStyles.AllowDecimalPoint |
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var taux);

            if (!periodeValide || !tauxValide || taux < 0)
            {
                continue;
            }

            if (dernierTaux is null ||
                moisReference > dernierTaux.MoisReference)
            {
                dernierTaux = new TauxHypothecaireReference(
                    TauxAnnuelPourcent: taux,
                    MoisReference: moisReference,
                    Source: Source,
                    UrlSource: UrlSource,
                    RecupereLe: recupereLe,
                    FixationInitialeSuperieureAAnnees: 10);
            }
        }

        return dernierTaux
            ?? throw new InvalidDataException(
                "Aucun taux hypothécaire valide n'a été trouvé.");
    }

    private static int TrouverColonne(
        string[] entetes,
        string nom)
    {
        var index = Array.IndexOf(entetes, nom);

        if (index < 0)
        {
            throw new InvalidDataException(
                $"La colonne {nom} est absente du CSV.");
        }

        return index;
    }
}