namespace ImmoSphere.Domain.Exceptions;

/// <summary>L'utilisateur authentifié ne possède pas le rôle Administrateur (403 ADMIN_REQUIRED).</summary>
public sealed class AdminRequiredException : Exception
{
    public AdminRequiredException()
        : base("Droits administrateur requis.")
    {
    }
}

/// <summary>L'utilisateur ciblé par une action d'administration est introuvable (404).</summary>
public sealed class AdminUserNotFoundException : Exception
{
    public AdminUserNotFoundException()
        : base("Utilisateur introuvable.")
    {
    }
}

/// <summary>Conflit métier ou de concurrence lors de la gestion des administrateurs (409).</summary>
public enum ConflitAdmin
{
    DejaAdministrateur,
    RoleProfessionnelExistant,
    DernierAdministrateur,
    DejaRetire,
}

public sealed class ConflitAdminException : Exception
{
    public ConflitAdmin Conflit { get; }

    public ConflitAdminException(ConflitAdmin conflit, string message)
        : base(message)
    {
        Conflit = conflit;
    }
}

/// <summary>Paramètre de recherche ou de pagination invalide dans l'espace administrateur (400).</summary>
public enum RegleRechercheAdmin
{
    TexteTropLong,
    PageInvalide,
    TaillePageInvalide,
}

public sealed class RechercheAdminInvalideException : Exception
{
    public RegleRechercheAdmin Regle { get; }

    public RechercheAdminInvalideException(RegleRechercheAdmin regle, string message)
        : base(message)
    {
        Regle = regle;
    }
}
