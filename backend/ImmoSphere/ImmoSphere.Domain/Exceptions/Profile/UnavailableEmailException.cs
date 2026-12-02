namespace ImmoSphere.Domain.Exceptions.Profile;

public class UnavailableEmailException : Exception
{
    public  UnavailableEmailException(string message) : base(message)
    {

    }
}