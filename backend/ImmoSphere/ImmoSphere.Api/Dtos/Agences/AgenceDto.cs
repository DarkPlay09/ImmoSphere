using System.Text.Json.Serialization;

namespace ImmoSphere.Api.Dtos.Agences;

/// <summary>
/// Contrat de <c>frontend/src/app/shared/agences/models/agence.model.ts</c>.
/// Les champs optionnels du front sont omis du JSON quand ils n'ont pas de valeur
/// (le front teste <c>undefined</c>, pas <c>null</c>). Les champs du front sans
/// colonne en base (district, ipiNumber, federiaMember, openingHours, about,
/// highlights) ne sont pas envoyés.
/// </summary>
public class AgenceDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LogoUrl { get; init; }

    public string City { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Street { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Number { get; init; }

    public string PostalCode { get; init; } = string.Empty;

    /// <summary>brussels | flanders | wallonia. Omis si le code postal ne permet pas de la déduire.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Region { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Phone { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Email { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Website { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Bce { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? IpiNumber { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OpeningHoursText { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LegalForm { get; init; }

    /// <summary>Année de fondation, omise si l'agence ne l'a pas renseignée.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? FoundedYear { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public AgenceSpecificationsDto Specifications { get; init; } = new();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Rating { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ReviewCount { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PropertyCount { get; init; }

    /// <summary>Six derniers biens vendus récemment par l'agence (sans prix ni adresse exacte).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AgenceSoldPropertyDto>? RecentSoldProperties { get; init; }

    /// <summary>Six derniers biens publiés à vendre ou à louer par l'agence.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AgenceAvailablePropertyDto>? AvailableProperties { get; init; }

    /// <summary>Membres actifs de l'agence visibles publiquement (sans adresse e-mail ni donnée privée).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AgenceTeamMemberDto>? Team { get; init; }
}

/// <summary>Aperçu public d'un bien vendu par une agence : photo, titre, type et commune uniquement.</summary>
public class AgenceSoldPropertyDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ImageUrl { get; init; }

    public string PropertyType { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
}

/// <summary>Aperçu public d'un bien actuellement proposé (à vendre ou à louer) par une agence.</summary>
public class AgenceAvailablePropertyDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ImageUrl { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? Price { get; init; }

    public string PropertyType { get; init; } = string.Empty;

    /// <summary>sale | rent</summary>
    public string TransactionType { get; init; } = AgenceApiValues.TransactionVente;

    public string City { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PostalCode { get; init; }
}

/// <summary>Membre actif d'une agence exposé publiquement : nom, photo et téléphone professionnel uniquement.</summary>
public class AgenceTeamMemberDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PhotoUrl { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Phone { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsManager { get; init; }
}

public class AgenceSpecificationsDto
{
    public string Zone { get; init; } = string.Empty;
    public string PropertyTypes { get; init; } = string.Empty;
    public string TransactionPoles { get; init; } = string.Empty;
    public IReadOnlyList<AgenceLanguageDto> Languages { get; init; } = [];
}

public class AgenceLanguageDto
{
    /// <summary>fr | nl | de | en</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Envoyé seulement à <c>true</c> (mention « maternelle »).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Native { get; init; }
}

/// <summary>Contrat de <c>AgenceSearchResult</c> (agence-search.model.ts).</summary>
public class AgenceSearchResultDto
{
    public IReadOnlyList<AgenceDto> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageCount { get; init; }
}
