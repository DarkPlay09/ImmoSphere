using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class UserRepository : IUserRepository, ILanguageRepository
{
    private readonly ILogger<UserRepository> _logger;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserRepository(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<UserRepository> logger)
    {
        _logger = logger;
        _context = context;
        _userManager = userManager;
    }

    public bool UserExists(string email)
    {
        string normalizedEmail = email.Trim().ToUpperInvariant();

        return _context.Users
            .Any(u => u.NormalizedEmail == normalizedEmail);
    }

    public async Task<string?> FindUnconfirmedUserIdAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var user = await _userManager.FindByEmailAsync(email.Trim());

        if (user == null || user.EmailConfirmed)
        {
            return null;
        }

        return user.Id;
    }

    public async Task<string> CreateUserAsync(
        string name,
        string givenName,
        string email,
        string password,
        string accountType,
        string? bceNumber = null,
        string language = "fr")
    {
        // 1. Déterminer le rôle
        string role = accountType.Trim().ToLowerInvariant() switch
        {
            "utilisateur" => RoleNames.Client,
            "agent" => RoleNames.AgentImmobilier,
            "notaire" => RoleNames.Notaire,
            _ => throw new ArgumentException("Type de compte invalide.")
        };

        // 2. Démarrer une transaction
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // 3. Créer l'utilisateur Identity
        var user = new ApplicationUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            EmailConfirmed = false
        };

        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description))
            );
        }

        // 4. Attribuer le rôle
        var roleResult = await _userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", roleResult.Errors.Select(e => e.Description))
            );
        }

        // 5. Créer le profil métier
        var profil = new UtilisateurEntity
        {
            IdentityUserId = user.Id,
            Nom = name.Trim(),
            LanguePreferee = language,
            Prenom = givenName.Trim(),
            NotaryBceNumber = role == RoleNames.Notaire ? bceNumber : null
        };

        _context.Utilisateurs.Add(profil);

        await _context.SaveChangesAsync();

        // Créer le profil notaire dès l'inscription, même sans adresse.
        if (role == RoleNames.Notaire)
        {
            _context.Notaries.Add(new NotaryEntity { UserId = profil.Id });
            await _context.SaveChangesAsync();
        }

        // 6. Valider la transaction
        await transaction.CommitAsync();

        return user.Id;
    }


    public async Task<bool> CheckPassFor(string login, string password)
    {
        // 1. Récupérer l'utilisateur via son email
        string normalizedEmail = login.Trim().ToUpperInvariant();

        var user = _context.Users
            .FirstOrDefault(u => u.NormalizedEmail == normalizedEmail);

        if (user == null || string.IsNullOrEmpty(user.PasswordHash))
        {
            return false;
        }

        // 2. Vérifier le mot de passe avec Identity
        var result = _userManager.PasswordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password
        );

        // 3. Retourner le résultat de la vérification
        return result != PasswordVerificationResult.Failed;
    }

    public async Task<(string Prenom, string Nom)?> GetProfileNameAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var profil = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Prenom, u.Nom })
            .FirstOrDefaultAsync(cancellationToken);

        return profil is null
            ? null
            : (profil.Prenom, profil.Nom);
    }

    public async Task<(string Email, string? PhoneNumber, string? Role, bool IsVerified)?> GetAccountInfoAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user?.Email == null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        var role = new[] { RoleNames.Administrateur, RoleNames.Notaire,
            RoleNames.AgentGestionnaire, RoleNames.AgentImmobilier, RoleNames.Client }
            .FirstOrDefault(roles.Contains);
        if (role == null && roles.Contains(RoleNames.ProprietaireParticulier))
            role = RoleNames.Client;

        var profile = await _context.Utilisateurs.AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdentityUserId == userId);
        bool isVerified = role == RoleNames.Notaire && profile != null &&
            await _context.Notaries.AsNoTracking().AnyAsync(n => n.UserId == profile.Id && n.IsVerified);

        return (user.Email, profile?.Telephone ?? user.PhoneNumber, role, isVerified);
    }

    public async Task<(string? PhotoUrl, bool HasAgency, string Language)> GetUserNavigationContextAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var context = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new
            {
                u.PhotoProfil,
                u.LanguePreferee,
                HasAgency = u.AgenceId != null
            })
            .FirstOrDefaultAsync(cancellationToken);

        return context is null
            ? (null, false, "fr")
            : (context.PhotoProfil, context.HasAgency, context.LanguePreferee);
    }

    public async Task<bool> UpdateLanguageAsync(string userId, string language, CancellationToken cancellationToken)
    {
        var profil = await _context.Utilisateurs.SingleOrDefaultAsync(
            u => u.IdentityUserId == userId, cancellationToken);
        if (profil == null) return false;

        profil.LanguePreferee = language;
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<(string? EnterpriseNumber, string? ApprovalNumber)> GetAgentProfessionalNumbersAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var numbers = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.NumeroEntreprise, u.NumeroAgrement })
            .FirstOrDefaultAsync(cancellationToken);

        return numbers is null
            ? (null, null)
            : (numbers.NumeroEntreprise, numbers.NumeroAgrement);
    }

    public async Task UpdateAgentProfessionalNumbersAsync(
        string identityUserId,
        string? phoneNumber,
        string? enterpriseNumber,
        string? approvalNumber,
        CancellationToken cancellationToken = default)
    {
        var profil = await _context.Utilisateurs
            .FirstOrDefaultAsync(u => u.IdentityUserId == identityUserId, cancellationToken);
        if (profil is null)
        {
            return;
        }

        if (phoneNumber is not null)
        {
            profil.Telephone = phoneNumber;
            var user = await _userManager.FindByIdAsync(identityUserId);
            if (user is not null && user.PhoneNumber != phoneNumber)
            {
                user.PhoneNumber = phoneNumber;
                await _userManager.UpdateAsync(user);
            }
        }

        profil.NumeroEntreprise = enterpriseNumber;
        profil.NumeroAgrement = approvalNumber;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsEmailAvailableAsync(
        string userId,
        string email)
    {
        string? normalizedEmail =
            _userManager.NormalizeEmail(email.Trim());

        return !await _context.Users.AnyAsync(u =>
            u.NormalizedEmail == normalizedEmail &&
            u.Id != userId);
    }

    public async Task<(string Id, string GivenName, string Name,
        string Email, string? PhoneNumber)> UpdateProfileAsync(
        string userId,
        string givenName,
        string name,
        string email,
        string? phoneNumber,
        string? emailChangeToken = null)
    {
        // 1. Récupérer le compte Identity
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            throw new KeyNotFoundException(
                "Utilisateur introuvable.");
        }

        // 2. Récupérer le profil métier
        var profil = await _context.Utilisateurs
            .FirstOrDefaultAsync(u => u.IdentityUserId == userId);

        if (profil == null)
        {
            throw new KeyNotFoundException(
                "Profil utilisateur introuvable.");
        }

        // 3. Démarrer une transaction
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // Annuler une ancienne demande en cours, sans perdre le statut acquis.
        if (profil.Prenom != givenName || profil.Nom != name ||
            !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase) || profil.Telephone != phoneNumber)
        {
            var notary = await _context.Notaries.SingleOrDefaultAsync(n => n.UserId == profil.Id);
            if (notary?.VerificationRequestId != null)
            {
                notary.VerificationRequestId = null;
            }
        }

        // 4. Modifier les informations personnelles
        profil.Prenom = givenName;
        profil.Nom = name;
        profil.Telephone = phoneNumber;

        // Synchroniser également le téléphone dans Identity
        if (user.PhoneNumber != phoneNumber)
        {
            user.PhoneNumber = phoneNumber;
            user.PhoneNumberConfirmed = false;
        }

        // 5. Vérifier si l'adresse e-mail a changé
        if (!string.Equals(
                user.Email,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(emailChangeToken))
            {
                throw new InvalidInformationsExeption(
                    "La nouvelle adresse e-mail doit être confirmée.", "EMAIL_CHANGE_CONFIRMATION_REQUIRED");
            }

            // Dans ImmoSphere, le UserName correspond à l'e-mail
            user.UserName = email;

            var emailResult = await _userManager.ChangeEmailAsync(
                user, email, emailChangeToken);

            CheckIdentityResult(emailResult);
        }

        // 6. Enregistrer les modifications Identity
        var result = await _userManager.UpdateAsync(user);

        CheckIdentityResult(result);

        // 7. Enregistrer les modifications du profil métier
        await _context.SaveChangesAsync();

        // 8. Valider la transaction
        await transaction.CommitAsync();

        return (
            user.Id,
            profil.Prenom,
            profil.Nom,
            user.Email!,
            profil.Telephone
        );
    }

    private static void CheckIdentityResult(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        if (result.Errors.Any(e =>
                e.Code == "DuplicateEmail" ||
                e.Code == "DuplicateUserName"))
        {
            throw new UnavailableEmailException(
                "Cette adresse e-mail est déjà utilisée.");
        }

        if (result.Errors.Any(e => e.Code == "InvalidToken"))
        {
            throw new InvalidInformationsExeption(
                "Le jeton de confirmation est invalide ou expiré.", "EMAIL_CHANGE_INVALID_TOKEN");
        }

        throw new InvalidOperationException(
            string.Join("; ",
                result.Errors.Select(e => e.Description)));
    }
}
