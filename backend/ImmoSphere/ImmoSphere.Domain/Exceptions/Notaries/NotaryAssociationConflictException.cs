namespace ImmoSphere.Domain.Exceptions.Notaries;

public class NotaryAssociationConflictException : Exception
{
    public NotaryAssociationConflictException()
        : base("Une association est déjà en attente ou acceptée pour ce bien.") { }
}
