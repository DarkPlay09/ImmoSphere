using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261215233000_AddBrusselsPebRatings")]
public sealed class AddBrusselsPebRatings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO peb_bien (libelle)
            SELECT valeur
            FROM unnest(ARRAY['A-', 'B+', 'B-', 'C+', 'C-', 'D+', 'D-', 'E+', 'E-']) AS valeurs(valeur)
            WHERE NOT EXISTS (SELECT 1 FROM peb_bien WHERE libelle = valeur);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DELETE FROM peb_bien p
            WHERE p.libelle = ANY(ARRAY['A-', 'B+', 'B-', 'C+', 'C-', 'D+', 'D-', 'E+', 'E-'])
              AND NOT EXISTS (SELECT 1 FROM bien b WHERE b.id_peb = p.id_peb);
            """);
    }
}
