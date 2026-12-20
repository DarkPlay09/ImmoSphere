using System.Net.Mail;
using System.Text.RegularExpressions;
using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services.Auth;

public class RegisterService : IRegisterService
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly IEmailConfirmationService _emailConfirmationService;
    private readonly ITokenService _tokenService;
    private readonly ILogger<RegisterService> _logger;
    private readonly BceVerificationService _bceVerificationService;

    public RegisterService(
        IUserRepository repo,
        IEmailService emailService,
        IEmailConfirmationService emailConfirmationService,
        ITokenService tokenService,
        ILogger<RegisterService> logger,
        BceVerificationService bceVerificationService)
    {
        _userRepository = repo;
        _emailService = emailService;
        _emailConfirmationService = emailConfirmationService;
        _tokenService = tokenService;
        _logger =  logger;
        _bceVerificationService = bceVerificationService;
    }

    public async Task CreateUserAsync(
        string name,
        string givenName,
        string email,
        string password,
        string accountType,
        bool conditions,
        string? bceNumber = null,
        string? phoneNumber = null,
        string? approvalNumber = null)
    {
        // 1. Vérification des données
        _logger.LogInformation("Vérification des entrées");
        bool isAgent = accountType.Trim().Equals("agent", StringComparison.OrdinalIgnoreCase);
        CheckEntries(conditions, name, givenName, email, password, isAgent, phoneNumber, bceNumber, approvalNumber);
        _logger.LogInformation("Les informations sont correctes");

        // Seuls les comptes notaires passent par la vérification BCE notaire (NACE 69102).
        var verifiedBce = accountType.Trim().Equals("notaire", StringComparison.OrdinalIgnoreCase)
            ? await _bceVerificationService.VerifyNotaryAsync(bceNumber)
            : null;

        // 2. Création de l'utilisateur
        var userId = await _userRepository.CreateUserAsync(
            name,
            givenName,
            email,
            password,
            accountType,
            verifiedBce
        );

        if (isAgent)
        {
            string normalizedPhone = Regex.Replace(phoneNumber!.Trim(), @"[\s.\-()]", "");
            await _userRepository.UpdateAgentProfessionalNumbersAsync(
                userId,
                normalizedPhone,
                bceNumber!.Trim(),
                approvalNumber!.Trim());
        }
        _logger.LogInformation($"L'utilisateur {email} à été crée");
        // 3. Génération du code
        _logger.LogInformation("Génération et envoi du code par mail");
        var code = await _emailConfirmationService.GenerateCodeAsync(userId);

        // 4. Construction de l'e-mail
        var subject = "Confirmez votre compte ImmoSphere";
        var body = GenerateMail(code);

        // 5. Envoi de l'e-mail
        await _emailService.SendEmailAsync(
            email,
            subject,
            body
        );
    }

    public async Task<string?> VerifyCodeAsync(string email, string code)
    {
        // 1. Vérifier et confirmer l'adresse e-mail
        bool isValid = await _emailConfirmationService.VerifyCodeAsync(
            email,
            code
        );

        if (!isValid)
        {
            _logger.LogWarning(
                "Code de confirmation invalide pour {Email}",
                email
            );

            return null;
        }

        // 2. Générer un token d'authentification
        string token = await _tokenService.GenerateTokenAsync(email,false);

        _logger.LogInformation(
            "Adresse confirmée et token généré pour {Email}",
            email
        );

        return token;
    }

    private void CheckEntries(
        bool conditions,
        string name,
        string givenName,
        string email,
        string password,
        bool isAgent,
        string? phoneNumber,
        string? bceNumber,
        string? approvalNumber)
    {
        if (!conditions)
        {
            throw new RegisterException.ConditionsNotAcceptedException(
                "Les conditions n'ont pas été acceptées");
        }

        if (isAgent)
        {
            ValidateAgentRequiredFields(givenName, name, email, phoneNumber, bceNumber, approvalNumber);
        }

        if (_userRepository.UserExists(email))
        {
            throw new RegisterException.EmailAlreadyExistsException(
                $"L'utilisateur ayant comme email {email} existe déjà.");
        }

        if (string.IsNullOrEmpty(password) ||
            !Regex.IsMatch(
                password,
                @"^(?=.*[A-Z])(?=.*[0-9]).{8,}$"))
        {
            throw new RegisterException.InvalidPasswordException(
                "Le mot de passe doit contenir au moins 8 caractères, une majuscule et un chiffre.");
        }
    }

    private static void ValidateAgentRequiredFields(
        string givenName,
        string name,
        string email,
        string? phoneNumber,
        string? enterpriseNumber,
        string? approvalNumber)
    {
        if (string.IsNullOrWhiteSpace(givenName))
        {
            throw new RegisterException.InvalidFieldException("AGENT_GIVEN_NAME_REQUIRED", "Le prénom est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new RegisterException.InvalidFieldException("AGENT_NAME_REQUIRED", "Le nom est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new RegisterException.InvalidFieldException("AGENT_EMAIL_REQUIRED", "L'adresse e-mail est obligatoire.");
        }

        if (!MailAddress.TryCreate(email.Trim(), out var parsedMail)
            || !string.Equals(parsedMail.Address, email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new RegisterException.InvalidFieldException("AGENT_EMAIL_INVALID", "L'adresse e-mail est invalide.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new RegisterException.InvalidFieldException("AGENT_PHONE_REQUIRED", "Le numéro de téléphone est obligatoire.");
        }

        string normalizedPhone = Regex.Replace(phoneNumber.Trim(), @"[\s.\-()]", "");
        if (!Regex.IsMatch(normalizedPhone, @"^\+?[0-9]{8,15}$"))
        {
            throw new RegisterException.InvalidFieldException("AGENT_PHONE_INVALID", "Le numéro de téléphone est invalide.");
        }

        if (string.IsNullOrWhiteSpace(enterpriseNumber))
        {
            throw new RegisterException.InvalidFieldException("AGENT_ENTERPRISE_NUMBER_REQUIRED", "Le numéro d'entreprise est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(approvalNumber))
        {
            throw new RegisterException.InvalidFieldException("AGENT_APPROVAL_NUMBER_REQUIRED", "Le numéro d'agrément est obligatoire.");
        }
    }

    private string GenerateMail(string code)
    {
        var body = $"""
                    <h2>Bienvenue sur ImmoSphere !</h2>
                    <p>Merci de vous être inscrit sur notre plateforme.</p>
                    <p>
                        Vous êtes en train de finaliser
                        la création de votre compte !
                    </p>
                    <p>
                        Votre code de confirmation est :
                        <strong>{code}</strong>
                    </p>
                    <p>
                        Ce code est valable pendant 10 minutes.
                    </p>
                    <p>
                        Si vous n'êtes pas à l'origine de cette
                        inscription, ignorez cet e-mail.
                    </p>
                    """;

        return body;
    }

    public async Task ResendConfirmationCodeAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        email = email.Trim();

        var userId = await _userRepository
            .FindUnconfirmedUserIdAsync(email);

        if (userId is null)
        {
            return;
        }

        var code = await _emailConfirmationService
            .GenerateResendCodeAsync(userId);

        if (code is null)
        {
            return;
        }

        const string subject = "Confirmez votre compte ImmoSphere";

        var body = GenerateMail(code);

        await _emailService.SendEmailAsync(
            email,
            subject,
            body);
        
        _logger.LogInformation(
            "Nouveau code de confirmation envoyé pour l'utilisateur {UserId}",
            userId);
    }
}