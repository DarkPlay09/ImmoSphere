using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Persistence.Seeders;

/// <summary>
/// Questions et réponses de démonstration de la FAQ (UC7) dans les 4 langues (fr, en, de, nl).
/// Idempotent : complète la catégorie et les traductions manquantes des questions déjà présentes
/// sans jamais supprimer ni écraser les données existantes.
/// </summary>
public static class FaqSeeder
{
    private static readonly FaqDemo[] QuestionsDemo =
    [
        new(
            CodeCategorie: "account",
            QuestionFr: "Comment créer un compte ImmoSphere ?",
            ReponseFr: "Cliquez sur « Se connecter » puis choisissez de créer un compte. Renseignez votre adresse e-mail et un mot de passe, puis confirmez votre adresse grâce au code reçu par e-mail.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I create an ImmoSphere account?",
                    "Click \"Sign in\" and choose to create an account. Enter your email address and a password, then confirm your address with the code sent by email."),
                new(LanguesFaq.Allemand,
                    "Wie erstelle ich ein ImmoSphere-Konto?",
                    "Klicken Sie auf „Anmelden“ und wählen Sie die Option zur Kontoerstellung. Geben Sie Ihre E-Mail-Adresse und ein Passwort ein und bestätigen Sie Ihre Adresse mit dem per E-Mail erhaltenen Code."),
                new(LanguesFaq.Neerlandais,
                    "Hoe maak ik een ImmoSphere-account aan?",
                    "Klik op ‘Aanmelden’ en kies ervoor een account aan te maken. Vul uw e-mailadres en een wachtwoord in en bevestig uw adres met de code die u per e-mail ontvangt."),
            ]),
        new(
            CodeCategorie: "account",
            QuestionFr: "Comment réinitialiser mon mot de passe ?",
            ReponseFr: "Sur la page de connexion, choisissez « Mot de passe oublié » et indiquez votre adresse e-mail. Vous recevrez un code pour définir un nouveau mot de passe.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I reset my password?",
                    "On the sign-in page, select \"Forgot password\" and enter your email address. You will receive a code to set a new password."),
                new(LanguesFaq.Allemand,
                    "Wie setze ich mein Passwort zurück?",
                    "Wählen Sie auf der Anmeldeseite „Passwort vergessen“ und geben Sie Ihre E-Mail-Adresse ein. Sie erhalten einen Code, um ein neues Passwort festzulegen."),
                new(LanguesFaq.Neerlandais,
                    "Hoe stel ik mijn wachtwoord opnieuw in?",
                    "Kies op de aanmeldpagina voor ‘Wachtwoord vergeten’ en vul uw e-mailadres in. U ontvangt een code om een nieuw wachtwoord in te stellen."),
            ]),
        new(
            CodeCategorie: "searchProperty",
            QuestionFr: "Comment rechercher un bien ?",
            ReponseFr: "Utilisez la barre de recherche ou les menus « Acheter » et « Louer », puis affinez les résultats avec les filtres de localisation, de prix et de caractéristiques.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I search for a property?",
                    "Use the search bar or the \"Buy\" and \"Rent\" menus, then narrow down the results with location, price and feature filters."),
                new(LanguesFaq.Allemand,
                    "Wie suche ich eine Immobilie?",
                    "Nutzen Sie die Suchleiste oder die Menüs „Kaufen“ und „Mieten“ und verfeinern Sie die Ergebnisse mit den Filtern für Standort, Preis und Merkmale."),
                new(LanguesFaq.Neerlandais,
                    "Hoe zoek ik een woning?",
                    "Gebruik de zoekbalk of de menu's ‘Kopen’ en ‘Huren’ en verfijn de resultaten met de filters voor locatie, prijs en kenmerken."),
            ]),
        new(
            CodeCategorie: "searchProperty",
            QuestionFr: "Comment enregistrer un bien en favoris ?",
            ReponseFr: "Une fois connecté, cliquez sur l'icône en forme de cœur d'une annonce. Vous retrouvez ensuite tous vos biens favoris depuis votre espace personnel.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I save a property to my favourites?",
                    "Once signed in, click the heart icon on a listing. You can then find all your favourite properties in your personal account."),
                new(LanguesFaq.Allemand,
                    "Wie speichere ich eine Immobilie als Favorit?",
                    "Klicken Sie nach der Anmeldung auf das Herzsymbol einer Anzeige. Alle gespeicherten Immobilien finden Sie anschließend in Ihrem persönlichen Bereich."),
                new(LanguesFaq.Neerlandais,
                    "Hoe sla ik een woning op als favoriet?",
                    "Klik na het aanmelden op het harticoon van een advertentie. U vindt daarna al uw favoriete panden terug in uw persoonlijke ruimte."),
            ]),
        new(
            CodeCategorie: "visitsAppointments",
            QuestionFr: "Comment demander une visite immobilière ?",
            ReponseFr: "Ouvrez la fiche du bien et choisissez l'un des créneaux proposés par l'agence ou le vendeur. Vous recevez une confirmation dès que le rendez-vous est accepté.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I request a property viewing?",
                    "Open the property listing and pick one of the time slots offered by the agency or seller. You will receive a confirmation as soon as the appointment is accepted."),
                new(LanguesFaq.Allemand,
                    "Wie vereinbare ich eine Besichtigung?",
                    "Öffnen Sie das Exposé der Immobilie und wählen Sie eines der vom Makler oder Verkäufer angebotenen Zeitfenster. Sobald der Termin bestätigt wird, erhalten Sie eine Bestätigung."),
                new(LanguesFaq.Neerlandais,
                    "Hoe vraag ik een bezichtiging aan?",
                    "Open de pagina van het pand en kies een van de tijdsloten die door het makelaarskantoor of de verkoper worden voorgesteld. U ontvangt een bevestiging zodra de afspraak is goedgekeurd."),
            ]),
        new(
            CodeCategorie: "visitsAppointments",
            QuestionFr: "Comment fonctionne une visite virtuelle 360° ?",
            ReponseFr: "Lorsqu'un bien propose une visite 360°, vous pouvez explorer ses vues panoramiques et passer d'une pièce à une autre grâce aux commandes disponibles.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How does a 360° virtual tour work?",
                    "When a property offers a 360° tour, you can explore its panoramic views and move from one room to another using the on-screen controls."),
                new(LanguesFaq.Allemand,
                    "Wie funktioniert ein virtueller 360°-Rundgang?",
                    "Wenn eine Immobilie einen 360°-Rundgang anbietet, können Sie die Panoramaansichten erkunden und über die Bedienelemente von Raum zu Raum wechseln."),
                new(LanguesFaq.Neerlandais,
                    "Hoe werkt een virtuele 360°-rondleiding?",
                    "Wanneer een pand een 360°-rondleiding aanbiedt, kunt u de panoramabeelden verkennen en via de bedieningsknoppen van de ene kamer naar de andere gaan."),
            ]),
        new(
            CodeCategorie: "publishProperty",
            QuestionFr: "Comment publier un bien ?",
            ReponseFr: "Connectez-vous avec un compte autorisé, cliquez sur « Publier un bien » et complétez les informations demandées : description, photos, prix et certificat PEB.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I publish a listing?",
                    "Sign in with an authorised account, click \"List a property\" and complete the requested details: description, photos, price and EPC certificate."),
                new(LanguesFaq.Allemand,
                    "Wie veröffentliche ich eine Immobilie?",
                    "Melden Sie sich mit einem berechtigten Konto an, klicken Sie auf „Immobilie veröffentlichen“ und füllen Sie die erforderlichen Angaben aus: Beschreibung, Fotos, Preis und EPB-Ausweis."),
                new(LanguesFaq.Neerlandais,
                    "Hoe publiceer ik een woning?",
                    "Meld u aan met een bevoegd account, klik op ‘Een pand publiceren’ en vul de gevraagde gegevens in: beschrijving, foto's, prijs en EPC-attest."),
            ]),
        new(
            CodeCategorie: "publishProperty",
            QuestionFr: "Puis-je enregistrer une annonce sans la publier ?",
            ReponseFr: "Oui. Une annonce peut être enregistrée comme brouillon et complétée plus tard. Elle n'est visible par les visiteurs qu'après sa publication.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "Can I save a listing without publishing it?",
                    "Yes. A listing can be saved as a draft and completed later. It only becomes visible to visitors once published."),
                new(LanguesFaq.Allemand,
                    "Kann ich eine Anzeige speichern, ohne sie zu veröffentlichen?",
                    "Ja. Eine Anzeige kann als Entwurf gespeichert und später vervollständigt werden. Sie wird für Besucher erst nach der Veröffentlichung sichtbar."),
                new(LanguesFaq.Neerlandais,
                    "Kan ik een advertentie opslaan zonder ze te publiceren?",
                    "Ja. Een advertentie kan als concept worden opgeslagen en later worden aangevuld. Ze wordt pas zichtbaar voor bezoekers na publicatie."),
            ]),
        new(
            CodeCategorie: "notariesReviews",
            QuestionFr: "Suis-je obligé de choisir un notaire sur ImmoSphere ?",
            ReponseFr: "Non. Les notaires présents sur ImmoSphere vous sont proposés pour faciliter vos démarches, mais vous restez libre de faire appel au notaire de votre choix.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "Do I have to choose a notary on ImmoSphere?",
                    "No. The notaries listed on ImmoSphere are offered to simplify your process, but you remain free to work with the notary of your choice."),
                new(LanguesFaq.Allemand,
                    "Muss ich einen Notar über ImmoSphere auswählen?",
                    "Nein. Die auf ImmoSphere aufgeführten Notare sollen Ihre Schritte erleichtern, aber Sie können jederzeit frei den Notar Ihrer Wahl beauftragen."),
                new(LanguesFaq.Neerlandais,
                    "Ben ik verplicht een notaris via ImmoSphere te kiezen?",
                    "Nee. De notarissen op ImmoSphere worden voorgesteld om uw stappen te vergemakkelijken, maar u blijft vrij om een notaris naar keuze in te schakelen."),
            ]),
        new(
            CodeCategorie: "notariesReviews",
            QuestionFr: "Comment publier un avis sur un bien acheté ?",
            ReponseFr: "Une fois la vente finalisée, rendez-vous dans la rubrique « Mes avis » de votre espace personnel pour évaluer le bien et l'accompagnement reçu.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I post a review on a property I bought?",
                    "Once the sale is finalised, open the \"My reviews\" section in your personal account to rate the property and the support you received."),
                new(LanguesFaq.Allemand,
                    "Wie veröffentliche ich eine Bewertung zu einer gekauften Immobilie?",
                    "Sobald der Verkauf abgeschlossen ist, können Sie im Bereich „Meine Bewertungen“ Ihres persönlichen Kontos die Immobilie und die erhaltene Begleitung bewerten."),
                new(LanguesFaq.Neerlandais,
                    "Hoe plaats ik een beoordeling over een gekocht pand?",
                    "Zodra de verkoop is afgerond, gaat u naar ‘Mijn beoordelingen’ in uw persoonlijke ruimte om het pand en de begeleiding te beoordelen."),
            ]),
        new(
            CodeCategorie: "notariesReviews",
            QuestionFr: "Comment contacter une agence ?",
            ReponseFr: "Ouvrez la fiche de l'agence ou du notaire : ses coordonnées et ses informations de contact y sont indiquées.",
            Traductions:
            [
                new(LanguesFaq.Anglais,
                    "How do I contact an agency?",
                    "Open the agency or notary profile page: their contact details and direct contact information are displayed there."),
                new(LanguesFaq.Allemand,
                    "Wie kontaktiere ich eine Immobilienagentur?",
                    "Öffnen Sie die Profilseite der Agentur oder des Notars: Dort finden Sie alle Kontaktdaten."),
                new(LanguesFaq.Neerlandais,
                    "Hoe neem ik contact op met een makelaarskantoor?",
                    "Open de pagina van het makelaarskantoor of de notaris: daar vindt u alle contactgegevens terug."),
            ]),
    ];

    public static async Task SeedDemoFaqsAsync(ApplicationDbContext db)
    {
        var categoriesParCode = await db.CategoriesFaq
            .ToDictionaryAsync(c => c.Code, c => c.Id);

        var faqsExistantes = await db.Faqs
            .Include(f => f.Traductions)
            .ToListAsync();

        foreach (var demo in QuestionsDemo)
        {
            int? categorieId = categoriesParCode.TryGetValue(demo.CodeCategorie, out int id) ? id : null;
            var existante = faqsExistantes.FirstOrDefault(f => f.Titre == demo.QuestionFr);

            if (existante is null)
            {
                existante = new FaqEntity
                {
                    Titre = demo.QuestionFr,
                    Libelle = demo.ReponseFr,
                    CategorieFaqId = categorieId,
                };
                db.Faqs.Add(existante);
                faqsExistantes.Add(existante);
            }
            else if (existante.CategorieFaqId is null && categorieId is not null)
            {
                existante.CategorieFaqId = categorieId;
            }

            foreach (var traduction in demo.Traductions)
            {
                bool dejaPresente = existante.Traductions.Any(t => t.CodeLangue == traduction.CodeLangue);
                if (!dejaPresente)
                {
                    existante.Traductions.Add(new FaqTraductionEntity
                    {
                        CodeLangue = traduction.CodeLangue,
                        Titre = traduction.Question,
                        Libelle = traduction.Reponse,
                    });
                }
            }
        }
    }

    private sealed record TraductionDemo(string CodeLangue, string Question, string Reponse);

    private sealed record FaqDemo(
        string CodeCategorie,
        string QuestionFr,
        string ReponseFr,
        IReadOnlyList<TraductionDemo> Traductions);
}
