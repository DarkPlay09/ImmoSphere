namespace ImmoSphere.Domain.Exceptions.Notaries;

public class InvalidNotarySearchException : Exception
{
    public InvalidNotarySearchException(string message) : base(message)
    {
    }
}
