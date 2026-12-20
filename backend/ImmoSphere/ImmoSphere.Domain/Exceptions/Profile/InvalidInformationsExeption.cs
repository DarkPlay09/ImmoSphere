namespace ImmoSphere.Domain.Exceptions.Profile;

public class InvalidInformationsExeption : Exception
{
    public string? Code { get; }

    public InvalidInformationsExeption(string message, string? code = null) : base(message)
    {
        Code = code;
    }
}
