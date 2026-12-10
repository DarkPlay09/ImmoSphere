using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Informe le demandeur de la décision prise sur sa demande professionnelle (UC 39).</summary>
public interface INotificationDemandesProService
{
    Task NotifierDecisionAsync(
        string email,
        string prenom,
        TypeDemandePro type,
        string entiteNom,
        DecisionDemandePro decision);
}
