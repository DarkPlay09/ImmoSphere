namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Notifications par e-mail envoyées lors de l'attribution ou du retrait des droits administrateur (UC35).</summary>
public interface INotificationAdminService
{
    Task NotifierAttributionAsync(string email, string prenom);
    Task NotifierRetraitAsync(string email, string prenom);
}
