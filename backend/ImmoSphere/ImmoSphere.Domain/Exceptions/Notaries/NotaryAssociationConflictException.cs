namespace ImmoSphere.Domain.Exceptions.Notaries;

public class NotaryAssociationConflictException : Exception
{
    public NotaryAssociationConflictException()
        : base("Une demande est déjà en attente pour ce bien.") { }
}
