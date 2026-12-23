namespace ImmoSphere.Domain.Core.Faq;

public static class LanguesFaq
{
    public const string Francais = SupportedLanguages.Francais;
    public const string Anglais = SupportedLanguages.Anglais;
    public const string Allemand = SupportedLanguages.Allemand;
    public const string Neerlandais = SupportedLanguages.Neerlandais;
    public const string ParDefaut = SupportedLanguages.ParDefaut;

    public static IReadOnlyList<string> Supportees => SupportedLanguages.Supportees;
    public static string Normaliser(string? langue) => SupportedLanguages.Normaliser(langue);
}
