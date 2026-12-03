using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdaptDisponibiliteIndexForHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_disponibilite_bien_date_heure",
                table: "disponibilite");

            migrationBuilder.CreateIndex(
                name: "IX_disponibilite_bien_date_heure",
                table: "disponibilite",
                columns: new[] { "id_bien", "date", "heure" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_disponibilite_bien_date_heure",
                table: "disponibilite");

            migrationBuilder.CreateIndex(
                name: "UX_disponibilite_bien_date_heure",
                table: "disponibilite",
                columns: new[] { "id_bien", "date", "heure" },
                unique: true);
        }
    }
}
