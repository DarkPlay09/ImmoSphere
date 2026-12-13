using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Financement;
using ImmoSphere.Infrastructure.Cloudinary;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ImmoSphere.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.AddCouvertureInternet();
        services.AddPersistence(configuration);
        services.AddCouvertureInternet();
        services.AddFinancement();
        services.AddScoped<AdresseBienRepository>();

        // Data Protection
        services.AddDataProtection();

        services.AddOptions<CloudinaryOptions>()
            .Bind(configuration.GetSection("Cloudinary"))
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.CloudName)
                && options.CloudName.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
                && !string.IsNullOrWhiteSpace(options.ApiKey)
                && !string.IsNullOrWhiteSpace(options.ApiSecret)
                && !string.IsNullOrWhiteSpace(options.EditModel),
                "Configure les identifiants Cloudinary et le modèle d’édition.");
        services.AddHttpClient<CloudinaryImageEditor>(client =>
            {
                client.BaseAddress = new Uri("https://api.cloudinary.com/");
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false
            });
        services.AddScoped<RetouchePhotoIaService>();

        // ASP.NET Core Identity
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        return services;
    }

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("La chaîne de connexion est manquante.");

        return services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
    }

    public static IServiceCollection AddCouvertureInternet(this IServiceCollection services)
    {
        services.AddHttpClient<IbptFixedInternetClient>(client =>
            {
                client.BaseAddress = new Uri("https://geo.bipt-data.be/");
                client.Timeout = TimeSpan.FromSeconds(10);
            })
            .RemoveAllLoggers();

        services.AddMemoryCache();
        services.AddHttpClient<BestAddressGeocoder>(client =>
            {
                client.BaseAddress = new Uri("https://best.pr.fedservices.be/api/opendata/best/v1/belgianAddress/v2/");
                client.Timeout = TimeSpan.FromSeconds(10);
            })
            .RemoveAllLoggers();

        services.AddScoped<BienCouvertureInternetRepository>();
        services.AddScoped<IBienCouvertureInternetRepository>(provider =>
            provider.GetRequiredService<BienCouvertureInternetRepository>());
        services.AddScoped<VerificationCouvertureInternet>();
        services.AddScoped<RattrapageCouvertureInternet>();

        return services;
    }
    
    public static IServiceCollection AddFinancement(
        this IServiceCollection services)
    {
        services.AddMemoryCache();

        services.TryAddSingleton<TimeProvider>(
            TimeProvider.System);

        services.AddHttpClient<FournisseurTauxBce>(client =>
        {
            client.BaseAddress = new Uri(
                "https://data-api.ecb.europa.eu/");

            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddTransient<IFournisseurTauxHypothecaireReference>(
            provider => provider.GetRequiredService<FournisseurTauxBce>());

        services.AddSingleton<CacheTauxHypothecaireReference>();

        services.AddScoped<
            IServiceTauxHypothecaireReference,
            ServiceTauxHypothecaireReference>();

        return services;
    }
}
