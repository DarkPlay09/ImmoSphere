namespace ImmoSphere.Domain.Services.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string to, EmailMessage message);
}
