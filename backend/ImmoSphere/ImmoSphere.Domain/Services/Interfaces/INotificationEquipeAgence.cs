namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Prévient un agent de son arrivée dans une agence ou de son retrait ; un échec d'envoi est seulement journalisé.</summary>
public interface INotificationEquipeAgence
{
    Task NotifierRattachementAsync(string email, string prenom, string nomAgence);

    Task NotifierRetraitAsync(string email, string prenom, string nomAgence);

    Task NotifierPromotionGestionnaireAsync(string email, string prenom, string nomAgence);
}
