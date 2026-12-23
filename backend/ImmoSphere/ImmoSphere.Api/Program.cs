using Serilog;
using ImmoSphere.Api.Middlewares;
using ImmoSphere.Api.Security;
using ImmoSphere.Api.Services;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Auth;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Seeders;
using ImmoSphere.Infrastructure.Repositories;
using ImmoSphere.Infrastructure.Services.Email;
using ImmoSphere.Infrastructure.Services.Paiement;
using ImmoSphere.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;

bool estRattrapageCouverture = args is [CommandeRattrapageCouverture.Nom, ..];
var builder = WebApplication.CreateBuilder(estRattrapageCouverture ? [] : args);

if (estRattrapageCouverture)
{
    Environment.ExitCode = await CommandeRattrapageCouverture.ExecuterAsync(builder, args[1..]);
    return;
}

// ==========================================
// SERILOG
// ==========================================

builder.Services.AddSerilog((services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});

// ==========================================
// SERVICES API
// ==========================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// ==========================================
// SÉCURITÉ CSRF
// ==========================================

builder.Services.AddAntiforgery(options =>
{
    // En-tête que le frontend devra envoyer.
    options.HeaderName = "X-XSRF-TOKEN";

    // Cookie technique contenant le jeton antiforgery.
    options.Cookie.Name = "ImmoSphere.Antiforgery";

    options.Cookie.HttpOnly = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// ==========================================
// INFRASTRUCTURE (PostgreSQL, DbContext...)
// ==========================================

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IEmailService, LocalizedEmailService>();
builder.Services.AddScoped<IEmailTransport, SmtpEmailService>();
builder.Services.AddScoped<IEmailWithAttachmentsService, LocalizedEmailService>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();

// ==========================================
// ASP.NET CORE IDENTITY
// ==========================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Utilisateurs
        options.User.RequireUniqueEmail = true;

        // Sécurité des mots de passe
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.SignIn.RequireConfirmedEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

var jwtKey = Convert.FromBase64String(
    builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Clé JWT manquante.")
);

if (jwtKey.Length < 32)
    throw new InvalidOperationException("Clé JWT trop courte.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],

            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(jwtKey),

            NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,

            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (!context.Request.Headers.ContainsKey("Authorization") &&
                    context.Request.Cookies.TryGetValue(
                        AuthSessionCookie.Name,
                        out var jwt))
                {
                    context.Token = jwt;
                }

                return Task.CompletedTask;
            }
        };
    });

// Service pour inscrire les utilisateurs
builder.Services.AddScoped<UtilisateurRegistrationService>();

// Autorisation des accès
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AdminPolicies.Administrateur, policy =>
        policy.RequireAuthenticatedUser().RequireRole(RoleNames.Administrateur));
});

// ==========================================
// LIMITATION DES REQUÊTES
// ==========================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("retouches-ia", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
            ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("resend-confirmation", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
            context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }
        )
    );

    options.AddPolicy("changement-adresse-email", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
            ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    // Changement de mot de passe depuis le profil : limite les essais du mot de passe actuel (par compte).
    options.AddPolicy("changement-mot-de-passe", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
            ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

// ==========================================
// CORS (FRONT-END ANGULAR)
// ==========================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDev", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ==========================================
// Inscription des repositories
// ==========================================
//                          Interface, Classe qui l'implémente
builder.Services.AddScoped<IBienRepository, BienRepository>();
builder.Services.AddScoped<IBienPhotoRepository, BienPhotoRepository>();
builder.Services.AddScoped<IBienMediaRepository, BienMediaRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAgenceRepository, AgenceRepository>();
builder.Services.AddScoped<IAvisRepository, AvisRepository>();
builder.Services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
builder.Services.AddScoped<IFaqRepository, FaqRepository>();
builder.Services.AddScoped<INotariesRepository, NotariesRepository>();
builder.Services.AddScoped<INotaryAssociationRepository, NotaryAssociationRepository>();
builder.Services.AddScoped<INotaryCaseRepository, NotaryCaseRepository>();
builder.Services.AddScoped<INotaryProfileRepository, NotaryProfileRepository>();
builder.Services.AddScoped<INotaryReviewsRepository, NotaryReviewsRepository>();
builder.Services.AddScoped<IFavoriRepository, FavoriRepository>();
builder.Services.AddScoped<IHistoriqueConsultationBienRepository, HistoriqueConsultationBienRepository>();
builder.Services.AddScoped<IDisponibiliteRepository, DisponibiliteRepository>();
builder.Services.AddScoped<IRendezVousRepository, RendezVousRepository>();
builder.Services.AddScoped<IRendezVousService, RendezVousService>();
builder.Services.AddScoped<IAvisVenteRepository, AvisVenteRepository>();
builder.Services.AddScoped<IGestionAgenceRepository, GestionAgenceRepository>();
builder.Services.AddScoped<IProfilAgentRepository, ProfilAgentRepository>();
builder.Services.AddScoped<IMotDePasseRepository, MotDePasseRepository>();
builder.Services.AddScoped<IEquipeAgenceRepository, EquipeAgenceRepository>();
builder.Services.AddScoped<IRattachementAgentRepository, RattachementAgentRepository>();
builder.Services.AddScoped<IRetraitRoleGestionnaireRepository, RetraitRoleGestionnaireRepository>();
builder.Services.AddScoped<IAvisGestionAgenceRepository, AvisGestionAgenceRepository>();
builder.Services.AddScoped<ISignalementAvisRepository, SignalementAvisRepository>();
builder.Services.AddScoped<IAbonnementAgenceRepository, AbonnementAgenceRepository>();
builder.Services.AddScoped<IAbonnementPersonnelRepository, AbonnementPersonnelRepository>();
builder.Services.AddSingleton(
    builder.Configuration.GetSection("Paiement:Simulation").Get<ConfigurationPaiementSimule>()
    ?? new ConfigurationPaiementSimule());
builder.Services.AddSingleton<IPasserelleDePaiement, PasserelleDePaiementSimulee>();
builder.Services.AddScoped<IAnnoncesAgenceRepository, AnnoncesAgenceRepository>();
builder.Services.AddScoped<IRendezVousAgenceRepository, RendezVousAgenceRepository>();
builder.Services.AddScoped<ILanguageRepository, UserRepository>();

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
var advertisementConfiguration =
    builder.Configuration.GetSection("Annonces")
        .Get<ConfigurationAnnonces>()
    ?? new ConfigurationAnnonces();
builder.Services.AddSingleton(advertisementConfiguration);
builder.Services.AddScoped<IPhotoStorage, LocalPhotoStorage>();
builder.Services.AddScoped<IBienAssetStorage, LocalBienAssetStorage>();
builder.Services.AddScoped<IEtatCommercialBienRepository, EtatCommercialBienRepository>();

builder.Services.AddHostedService<ExpirationModificationsRendezVousService>();
builder.Services.AddHostedService<NotificationRendezVousBackgroundService>();
builder.Services.AddSingleton<VerificationCouvertureApresPublication>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<VerificationCouvertureApresPublication>());
builder.Services.AddScoped<IGestionDisponibilitesRepository, GestionDisponibilitesRepository>();
builder.Services.AddScoped<IAdminAccesRepository, AdminAccesRepository>();
builder.Services.AddScoped<IAdministrateurRepository, AdministrateurRepository>();
builder.Services.AddScoped<IVerificationSuspensionRepository, VerificationSuspensionRepository>();
builder.Services.AddScoped<IModerationUtilisateursRepository, ModerationUtilisateursRepository>();
builder.Services.AddScoped<IModerationAnnoncesRepository, ModerationAnnoncesRepository>();
builder.Services.AddScoped<IAnnoncesAdminRepository, AnnoncesAdminRepository>();
builder.Services.AddScoped<IModerationAvisRepository, ModerationAvisRepository>();
builder.Services.AddScoped<IAgencyRequestRepository, DemandesProRepository>();
builder.Services.AddScoped<IAgencyRequestService, AgencyRequestService>();
builder.Services.AddScoped<IDemandesProRepository, DemandesProRepository>();
builder.Services.AddScoped<IFaqAdminRepository, FaqAdminRepository>();
builder.Services.AddScoped<IConditionsUtilisationRepository, ConditionsUtilisationRepository>();
builder.Services.AddScoped<ITableauDeBordAdminRepository, TableauDeBordAdminRepository>();

// ==========================================
// Inscription des services
// ==========================================
//                          Interface, Classe qui l'implémente
builder.Services.AddScoped<INotaryReviewsService, NotaryReviewsService>();
builder.Services.AddScoped<IBienService, BienService>();
builder.Services.AddScoped<IBienPhotoService, BienPhotoService>();
builder.Services.AddScoped<IBienMediaService, BienMediaService>();
builder.Services.AddScoped<IRegisterService, RegisterService>();
builder.Services.AddScoped<ILanguageService, LanguageService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<BceVerificationService>();
builder.Services.AddHttpClient<IBceRepository, BceRepository>(client =>
{
    client.BaseAddress = new Uri("https://api.busibee.be/");
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<IEmailConfirmationService, EmailConfirmationService>();
builder.Services.AddScoped<EmailChangeCodeService>();
builder.Services.AddScoped<IAgenceService, AgenceService>();
builder.Services.AddScoped<IAvisService, AvisService>();
builder.Services.AddScoped<ILoginService, LoginService>();
builder.Services.AddScoped<IFaqService, FaqService>();
builder.Services.AddScoped<INotariesService, NotariesService>();
builder.Services.AddScoped<INotaryAssociationService, NotaryAssociationService>();
builder.Services.AddScoped<INotaryCaseService, NotaryCaseService>();
builder.Services.AddScoped<INotaryDocumentEmailService, NotaryDocumentEmailService>();
builder.Services.AddScoped<INotaryProfileService, NotaryProfileService>();
builder.Services.AddScoped<IFavoriService, FavoriService>();
builder.Services.AddScoped<IHistoriqueConsultationBienService, HistoriqueConsultationBienService>();
builder.Services.AddScoped<IAvisVenteService, AvisVenteService>();
builder.Services.AddScoped<IUpdateProfileService, UpdateProfileService>();
builder.Services.AddScoped<IEtatCommercialBienService, EtatCommercialBienService>();
builder.Services.AddScoped<IGestionDisponibilitesService, GestionDisponibilitesService>();
builder.Services.AddScoped<IGestionAgenceService, GestionAgenceService>();
builder.Services.AddScoped<IEquipeAgenceService, EquipeAgenceService>();
builder.Services.AddScoped<IRattachementAgentService, RattachementAgentService>();
builder.Services.AddScoped<INotificationEquipeAgence, NotificationEquipeAgenceService>();
builder.Services.AddScoped<IPromotionGestionnaireService, PromotionGestionnaireService>();
builder.Services.AddScoped<IRetraitRoleGestionnaireService, RetraitRoleGestionnaireService>();
builder.Services.AddScoped<IAvisGestionAgenceService, AvisGestionAgenceService>();
builder.Services.AddScoped<ISignalementAvisService, SignalementAvisService>();
builder.Services.AddScoped<IAbonnementAgenceService, AbonnementAgenceService>();
builder.Services.AddScoped<ISouscriptionAgenceService, SouscriptionAgenceService>();
builder.Services.AddScoped<IAbonnementPersonnelService, AbonnementPersonnelService>();
builder.Services.AddScoped<IVerificationAccesPremiumService, VerificationAccesPremiumService>();
builder.Services.AddScoped<IAnnoncesAgenceService, AnnoncesAgenceService>();
builder.Services.AddScoped<IRendezVousAgenceService, RendezVousAgenceService>();
builder.Services.AddScoped<ITableauDeBordAgenceService, TableauDeBordAgenceService>();
builder.Services.AddScoped<IProfilAgentService, ProfilAgentService>();
builder.Services.AddScoped<IChangementMotDePasseService, ChangementMotDePasseService>();
builder.Services.AddScoped<IAdminAccesService, AdminAccesService>();
builder.Services.AddScoped<IAdministrateurService, AdministrateurService>();
builder.Services.AddScoped<INotificationAdminService, NotificationAdminService>();
builder.Services.AddScoped<INotificationModerationService, NotificationModerationService>();
builder.Services.AddScoped<IModerationUtilisateursService, ModerationUtilisateursService>();
builder.Services.AddScoped<IModerationAnnoncesService, ModerationAnnoncesService>();
builder.Services.AddScoped<IAnnoncesAdminService, AnnoncesAdminService>();
builder.Services.AddScoped<IModerationAvisService, ModerationAvisService>();
builder.Services.AddScoped<IDemandesProService, DemandesProService>();
builder.Services.AddScoped<INotificationDemandesProService, NotificationDemandesProService>();
builder.Services.AddScoped<IFaqAdminService, FaqAdminService>();
builder.Services.AddScoped<IConditionsUtilisationService, ConditionsUtilisationService>();
builder.Services.AddScoped<ITableauDeBordAdminService, TableauDeBordAdminService>();

// ==========================================
// CONSTRUCTION DE L'APPLICATION
// ==========================================

var app = builder.Build();

// ==========================================
// ENDPOINTS DISPONIBLES EN DEVELOPMENT
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Endpoint temporaire pour tester PostgreSQL
    app.MapGet("/dev/database-check",
        async (ApplicationDbContext db) =>
        {
            var connected = await db.Database.CanConnectAsync();

            return connected
                ? Results.Ok("Connexion PostgreSQL réussie")
                : Results.Problem(
                    "Connexion PostgreSQL impossible",
                    statusCode: 503);
        });
}

// ==========================================
// INITIALISATION DES RÔLES ET DONNÉES
// ==========================================

// Les migrations EF Core doivent avoir été appliquées avant le démarrage.
// Les rôles fonctionnels sont nécessaires dans TOUS les environnements.
// Les données de démonstration sont optionnelles en production.
var seedDemoData = app.Environment.IsDevelopment() ||
                   app.Configuration.GetValue<bool>("Seed:DemoData");

// Les comptes de démonstration sont désactivés par défaut, y compris en production.
// Si activés, leur mot de passe doit venir de DemoSeed:Password.
var seedDemoUsers = app.Configuration.GetValue<bool>("Seed:DemoUsers");

if (seedDemoData && !seedDemoUsers)
{
    app.Logger.LogWarning(
        "Données de démonstration ignorées : Seed:DemoUsers doit être activé afin d'attribuer un annonceur à chaque bien.");
    seedDemoData = false;
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    // 0. En développement uniquement, applique les migrations EF Core en attente
    // afin d'éviter les décalages de schéma locaux (ex. colonnes ajoutées sur DemandesCreationAgence).
    if (app.Environment.IsDevelopment() && db.Database.IsRelational())
    {
        var pendingMigrations = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pendingMigrations.Count > 0)
        {
            await db.Database.MigrateAsync();
            app.Logger.LogInformation(
                "Migrations EF Core appliquées en développement : {Migrations}",
                string.Join(", ", pendingMigrations));
        }
    }

    // 1. Toujours créer les rôles manquants (idempotent).
    await IdentitySeeder.SeedRolesAsync(roleManager);
    app.Logger.LogInformation("Rôles Identity initialisés.");
    await DatabaseSeeder.SeedProvincesAsync(db);
    await DatabaseSeeder.SeedNotaryAssociationStatusesAsync(db);

    // 2. Comptes de démonstration, créés avant les annonces qui les référencent.
    if (seedDemoUsers)
    {
        var demoPassword = app.Configuration["DemoSeed:Password"];
        if (string.IsNullOrWhiteSpace(demoPassword))
        {
            throw new InvalidOperationException(
                "DemoSeed:Password est requis lorsque Seed:DemoUsers=true.");
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        await IdentitySeeder.SeedDemoUsersAsync(userManager, db, demoPassword);
        if (app.Environment.IsDevelopment())
            await IdentitySeeder.SeedDemoNotariesAsync(userManager, db, demoPassword);
        app.Logger.LogWarning("Des comptes de démonstration ont été initialisés.");
    }

    // 3. Tables de référence + annonces, agences et autres données de démonstration.
    if (seedDemoData)
    {
        await DatabaseSeeder.SeedAsync(db);
        app.Logger.LogInformation("Données immobilières de démonstration initialisées.");
        await ConditionsUtilisationSeeder.SeedAsync(db);

        // Avis et données de démonstration locales : jamais hors Development.
        if (app.Environment.IsDevelopment())
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            await AvisSeeder.SeedDemoAvisAsync(db);
            await VenteSeeder.SeedDemoVentesAsync(db);
            await RendezVousSeeder.SeedDemoRendezVousAsync(db);
            await ModerationSeeder.SeedDemoModerationAsync(db);
            await DemandesProSeeder.SeedDemoDemandesProAsync(db);
            await DemoProfilesEnrichmentSeeder.SeedAsync(db, userManager);
            await DemoClientNotaryActivitySeeder.SeedAsync(db);
        }
    }
}

// ==========================================
// LOGGING AU DÉMARRAGE
// ==========================================

app.Lifetime.ApplicationStarted.Register(() =>
{
    app.Logger.LogInformation(
        "Démarrage de {Application} en environnement {Environment} sur {Urls}",
        app.Environment.ApplicationName,
        app.Environment.EnvironmentName,
        string.Join(", ", app.Urls)
    );
});

// ==========================================
// PIPELINE HTTP
// ==========================================

// Logging des requêtes entrantes
app.UseMiddleware<LogOriginMiddleware>();

// Redirection HTTPS
app.UseHttpsRedirection();

app.UseRouting();

// Autoriser le front Angular
app.UseCors("AngularDev");

// Images et autres fichiers publics servis depuis wwwroot
app.UseStaticFiles();

// Authentification
app.UseAuthentication();
app.UseMiddleware<VerificationSuspensionMiddleware>();
app.UseRateLimiter();

// Autorisation
app.UseAuthorization();

// ==========================================
// VALIDATION CSRF DES SESSIONS PAR COOKIE
// ==========================================

app.Use(async (context, next) =>
{
    // Protection active uniquement lorsque
    // les cookies de session sont activés.
    var cookiesEnabled = app.Configuration
        .GetValue<bool>("Auth:SessionCookiesEnabled");

    // Les méthodes de lecture ne nécessitent pas
    // de jeton CSRF.
    var method = context.Request.Method;

    var isUnsafeMethod =
        !HttpMethods.IsGet(method) &&
        !HttpMethods.IsHead(method) &&
        !HttpMethods.IsOptions(method) &&
        !HttpMethods.IsTrace(method);

    // Vérifier que l'authentification utilise
    // réellement notre cookie de session.
    var hasSessionCookie = context.Request.Cookies
        .ContainsKey(AuthSessionCookie.Name);

    var hasAuthorizationHeader = context.Request.Headers
        .ContainsKey("Authorization");

    var isAuthenticated =
        context.User.Identity?.IsAuthenticated == true;

    var usesCookieAuthentication =
        hasSessionCookie &&
        !hasAuthorizationHeader &&
        isAuthenticated;

    if (
        cookiesEnabled &&
        isUnsafeMethod &&
        usesCookieAuthentication
    )
    {
        var antiforgery = context.RequestServices
            .GetRequiredService<IAntiforgery>();

        var isValid = await antiforgery
            .IsRequestValidAsync(context);

        if (!isValid)
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            await context.Response.WriteAsJsonAsync(new
            {
                message = "Jeton CSRF absent ou invalide."
            });

            return;
        }
    }

    await next();
});

// Endpoints
app.MapControllers();

// ==========================================
// ENDPOINT CSRF
// ==========================================

app.MapGet("/api/auth/csrf",
    (HttpContext context, IAntiforgery antiforgery) =>
    {
        // Générer un jeton associé au navigateur.
        var tokens = antiforgery.GetAndStoreTokens(context);

        // Éviter la mise en cache de cette réponse.
        context.Response.Headers["Cache-Control"] = "no-store";

        return Results.Ok(new
        {
            csrfToken = tokens.RequestToken
        });
    });

// ==========================================
// DÉMARRAGE
// ==========================================

app.Run();
