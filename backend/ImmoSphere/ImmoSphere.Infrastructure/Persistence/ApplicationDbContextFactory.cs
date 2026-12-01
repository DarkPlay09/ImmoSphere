using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ImmoSphere.Infrastructure.Persistence;

/// <summary>
/// Permet aux outils EF Core de créer le DbContext
/// sans démarrer toute l'API ASP.NET Core.
/// </summary>
public sealed class ApplicationDbContextFactory
    : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // En production, la connexion est fournie
        // par les variables d'environnement Docker.
        var connectionString = Environment.GetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection"
        );

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Connexion fictive utilisée uniquement pour générer
            // ou vérifier les migrations sans accéder à une vraie BD.
            connectionString =
                "Host=127.0.0.1;" +
                "Port=1;" +
                "Database=immosphere_design_time;" +
                "Username=design_time;" +
                "Password=unused";
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}