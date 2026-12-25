using Microsoft.EntityFrameworkCore.Migrations;

namespace ImmoSphere.Infrastructure.Persistence.Migrations;

public partial class AddPlusSubscription : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE abonnement SET prix = 19.99
            WHERE nom = 'Premium' AND duree = 30 AND prix = 10;

            INSERT INTO abonnement (nom, prix, duree)
            SELECT offre.nom, offre.prix, 30
            FROM (VALUES ('Plus', 9.99), ('Premium', 19.99)) AS offre(nom, prix)
            WHERE NOT EXISTS (
                SELECT 1 FROM abonnement a WHERE lower(trim(a.nom)) = lower(offre.nom)
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Conserver les lignes pour préserver les références des souscriptions existantes.
        migrationBuilder.Sql("""
            UPDATE abonnement SET prix = 10
            WHERE nom = 'Premium' AND duree = 30 AND prix = 19.99;
            """);
    }
}
