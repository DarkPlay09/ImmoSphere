using System.Net.Mail;
using System.Text.RegularExpressions;
using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

public class UpdateProfileService : IUpdateProfileService
{
    private const string RoleAgentImmobilier = "Agent immobilier";
    private const string RoleAgentGestionnaire = "Agent gestionnaire";

    private readonly IUserRepository _userRepository;

    public UpdateProfileService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<(string Id, string GivenName, string Name,
        string Email, string? PhoneNumber)> UpdateProfileAsync(
        string userId,
        string givenName,
        string name,
        string email,
        string? phoneNumber)
    {
        var updated = await UpdateProfileWithProfessionalFieldsAsync(
            userId,
            givenName,
            name,
            email,
            phoneNumber,
            enterpriseNumber: null,
            approvalNumber: null);

        return (updated.Id, updated.GivenName, updated.Name, updated.Email, updated.PhoneNumber);
    }

    public async Task<(string Id, string GivenName, string Name,
        string Email, string? PhoneNumber, string? EnterpriseNumber, string? ApprovalNumber)>
        UpdateProfileWithProfessionalFieldsAsync(
            string userId,
            string givenName,
            string name,
            string email,
            string? phoneNumber,
            string? enterpriseNumber,
            string? approvalNumber)
    {
        var account = await _userRepository.GetAccountInfoAsync(userId);
        bool isAgent = account?.Role is RoleAgentImmobilier or RoleAgentGestionnaire;

        // 1. Vérifier les entrées
        CheckEntries(givenName, name, email, phoneNumber, isAgent, enterpriseNumber, approvalNumber);

        // 2. Nettoyer les entrées
        givenName = givenName.Trim();
        name = name.Trim();
        email = email.Trim();

        phoneNumber = string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : Regex.Replace(phoneNumber, @"[\s.\-()]", "");

        string? cleanedEnterprise = string.IsNullOrWhiteSpace(enterpriseNumber) ? null : enterpriseNumber.Trim();
        string? cleanedApproval = string.IsNullOrWhiteSpace(approvalNumber) ? null : approvalNumber.Trim();

        // 3. Vérifier la disponibilité de l'adresse e-mail
        if (!await _userRepository.IsEmailAvailableAsync(userId, email))
        {
            throw new UnavailableEmailException("Cette adresse e-mail est déjà utilisée.");
        }

        // 4. Modifier les informations en base de données
        var updated = await _userRepository.UpdateProfileAsync(
            userId,
            givenName,
            name,
            email,
            phoneNumber);

        if (isAgent)
        {
            await _userRepository.UpdateAgentProfessionalNumbersAsync(
                userId,
                phoneNumber: null,
                cleanedEnterprise,
                cleanedApproval);
        }

        return (
            updated.Id,
            updated.GivenName,
            updated.Name,
            updated.Email,
            updated.PhoneNumber,
            isAgent ? cleanedEnterprise : null,
            isAgent ? cleanedApproval : null);
    }

    private static void CheckEntries(
        string givenName,
        string name,
        string email,
        string? phoneNumber,
        bool isAgent,
        string? enterpriseNumber,
        string? approvalNumber)
    {
        if (string.IsNullOrWhiteSpace(givenName))
        {
            throw new InvalidInformationsExeption(
                "Le prénom est obligatoire.",
                isAgent ? "AGENT_GIVEN_NAME_REQUIRED" : "GIVEN_NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidInformationsExeption(
                "Le nom est obligatoire.",
                isAgent ? "AGENT_NAME_REQUIRED" : "NAME_REQUIRED");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidInformationsExeption(
                "L'adresse e-mail est obligatoire.",
                isAgent ? "AGENT_EMAIL_REQUIRED" : "EMAIL_REQUIRED");
        }

        if (!MailAddress.TryCreate(email.Trim(), out var address)
            || !string.Equals(
                address.Address,
                email.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidInformationsExeption(
                "L'adresse e-mail est invalide.",
                isAgent ? "AGENT_EMAIL_INVALID" : "EMAIL_INVALID");
        }

        if (isAgent && string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new InvalidInformationsExeption(
                "Le numéro de téléphone est obligatoire.",
                "AGENT_PHONE_REQUIRED");
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            string normalizedPhone = Regex.Replace(phoneNumber, @"[\s.\-()]", "");
            if (!Regex.IsMatch(normalizedPhone, @"^\+?[0-9]{8,15}$"))
            {
                throw new InvalidInformationsExeption(
                    "Le numéro de téléphone est invalide.",
                    isAgent ? "AGENT_PHONE_INVALID" : "PHONE_INVALID");
            }
        }

        if (isAgent && string.IsNullOrWhiteSpace(enterpriseNumber))
        {
            throw new InvalidInformationsExeption(
                "Le numéro d'entreprise est obligatoire.",
                "AGENT_ENTERPRISE_NUMBER_REQUIRED");
        }

        if (isAgent && string.IsNullOrWhiteSpace(approvalNumber))
        {
            throw new InvalidInformationsExeption(
                "Le numéro d'agrément est obligatoire.",
                "AGENT_APPROVAL_NUMBER_REQUIRED");
        }
    }
}
