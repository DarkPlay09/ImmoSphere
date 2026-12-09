namespace ImmoSphere.Infrastructure.Identity;

/// <summary>Types de revendications Identity utilisés pour les métadonnées d'administration.</summary>
public static class AdminClaimTypes
{
    /// <summary>Date UTC (format ISO 8601) à laquelle le rôle Administrateur a été attribué.</summary>
    public const string DateAttributionAdmin = "immosphere:admin_granted_at";
}
