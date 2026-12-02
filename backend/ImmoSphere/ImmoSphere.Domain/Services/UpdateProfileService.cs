using System.Net.Mail;
using System.Text.RegularExpressions;
using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

public class UpdateProfileService : IUpdateProfileService
{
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
        // 1. Vérifier les entrées
        CheckEntries(givenName, name, email, phoneNumber);

        // 2. Nettoyer les entrées
        givenName = givenName.Trim();
        name = name.Trim();
        email = email.Trim();

        phoneNumber = string.IsNullOrWhiteSpace(phoneNumber)
            ? null
            : Regex.Replace(phoneNumber, @"[\s.\-]", "");

        // 3. Vérifier la disponibilité de l'adresse e-mail
        if (!await _userRepository.IsEmailAvailableAsync(
                userId, email))
        {
            throw new UnavailableEmailException(
                "Cette adresse e-mail est déjà utilisée.");
        }

        // 4. Modifier les informations en base de données
        return await _userRepository.UpdateProfileAsync(
            userId,
            givenName,
            name,
            email,
            phoneNumber);
    }

    private void CheckEntries(
        string givenName,
        string name,
        string email,
        string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(givenName))
        {
            throw new InvalidInformationsExeption(
                "Le prénom est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidInformationsExeption(
                "Le nom est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidInformationsExeption(
                "L'adresse e-mail est obligatoire.");
        }

        if (!MailAddress.TryCreate(email.Trim(), out var address)
            || !string.Equals(
                address.Address,
                email.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidInformationsExeption(
                "L'adresse e-mail est invalide.");
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            string normalizedPhone = Regex.Replace(
                phoneNumber, @"[\s.\-]", "");

            if (!Regex.IsMatch(normalizedPhone, @"^\+?[0-9]{8,15}$"))
            {
                throw new InvalidInformationsExeption(
                    "Le numéro de téléphone est invalide.");
            }
        }
    }
}