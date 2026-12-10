namespace ImmoSphere.Domain.Core.Faq;

/// <summary>Règles de saisie d'une question de la FAQ par l'administrateur (UC 38).</summary>
public static class ReglesFaqAdmin
{
    public const int LongueurMaxQuestion = 500;
    public const int LongueurMaxReponse = 5_000;
}

/// <summary>Question et réponse dans une langue.</summary>
public sealed record TexteFaq(string Question, string Reponse);

/// <summary>
/// Question de la FAQ vue par l'administrateur, avec ses textes dans chaque langue renseignée.
/// Le français est toujours présent : il sert de repli à la FAQ publique.
/// </summary>
public sealed record QuestionFaqAdmin(
    int Id,
    string? CodeCategorie,
    IReadOnlyDictionary<string, TexteFaq> Textes);

/// <summary>Saisie validée d'une question (création ou modification).</summary>
public sealed record SaisieQuestionFaq(
    string? CodeCategorie,
    IReadOnlyDictionary<string, TexteFaq> Textes);

public sealed record RechercheFaqAdmin(
    string? Texte,
    string? CodeCategorie,
    int Page,
    int TaillePage);

public sealed record PageQuestionsFaqAdmin(
    IReadOnlyList<QuestionFaqAdmin> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages,
    IReadOnlyList<string> Categories);
