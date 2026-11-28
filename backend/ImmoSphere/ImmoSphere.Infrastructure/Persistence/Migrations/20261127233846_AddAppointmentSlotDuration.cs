using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentSlotDuration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_disponibilite_id_bien",
                table: "disponibilite");

            migrationBuilder.AddColumn<int>(
                name: "duree_minutes",
                table: "rendez_vous",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "id_disponibilite",
                table: "rendez_vous",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "duree_minutes",
                table: "disponibilite",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.CreateIndex(
                name: "IX_rendez_vous_id_disponibilite",
                table: "rendez_vous",
                column: "id_disponibilite");

            migrationBuilder.AddCheckConstraint(
                name: "CK_rendez_vous_duree_positive",
                table: "rendez_vous",
                sql: "duree_minutes > 0");

            migrationBuilder.CreateIndex(
                name: "UX_disponibilite_bien_date_heure",
                table: "disponibilite",
                columns: new[] { "id_bien", "date", "heure" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_disponibilite_duree_positive",
                table: "disponibilite",
                sql: "duree_minutes > 0");

            migrationBuilder.AddForeignKey(
                name: "FK_rendez_vous_disponibilite_id_disponibilite",
                table: "rendez_vous",
                column: "id_disponibilite",
                principalTable: "disponibilite",
                principalColumn: "id_disponibilite",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_rendez_vous_disponibilite_id_disponibilite",
                table: "rendez_vous");

            migrationBuilder.DropIndex(
                name: "IX_rendez_vous_id_disponibilite",
                table: "rendez_vous");

            migrationBuilder.DropCheckConstraint(
                name: "CK_rendez_vous_duree_positive",
                table: "rendez_vous");

            migrationBuilder.DropIndex(
                name: "UX_disponibilite_bien_date_heure",
                table: "disponibilite");

            migrationBuilder.DropCheckConstraint(
                name: "CK_disponibilite_duree_positive",
                table: "disponibilite");

            migrationBuilder.DropColumn(
                name: "duree_minutes",
                table: "rendez_vous");

            migrationBuilder.DropColumn(
                name: "id_disponibilite",
                table: "rendez_vous");

            migrationBuilder.DropColumn(
                name: "duree_minutes",
                table: "disponibilite");

            migrationBuilder.CreateIndex(
                name: "IX_disponibilite_id_bien",
                table: "disponibilite",
                column: "id_bien");
        }
    }
}
