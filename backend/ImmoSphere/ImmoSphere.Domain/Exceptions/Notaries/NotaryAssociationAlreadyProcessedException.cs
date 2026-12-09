namespace ImmoSphere.Domain.Exceptions.Notaries;

public class NotaryAssociationAlreadyProcessedException : Exception
{
    public NotaryAssociationAlreadyProcessedException()
        : base("Cette demande n'est plus en attente.") { }
}
