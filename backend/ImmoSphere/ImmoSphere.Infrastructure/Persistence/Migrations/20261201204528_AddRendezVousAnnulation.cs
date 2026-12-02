using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRendezVousAnnulation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "annule_le_utc",
                table: "rendez_vous",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "id_utilisateur_annulation",
                table: "rendez_vous",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motif_annulation",
                table: "rendez_vous",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_rendez_vous_id_utilisateur_annulation",
                table: "rendez_vous",
                column: "id_utilisateur_annulation");

            migrationBuilder.AddForeignKey(
                name: "FK_rendez_vous_utilisateur_id_utilisateur_annulation",
                table: "rendez_vous",
                column: "id_utilisateur_annulation",
                principalTable: "utilisateur",
                principalColumn: "id_utilisateur",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_rendez_vous_utilisateur_id_utilisateur_annulation",
                table: "rendez_vous");

            migrationBuilder.DropIndex(
                name: "IX_rendez_vous_id_utilisateur_annulation",
                table: "rendez_vous");

            migrationBuilder.DropColumn(
                name: "annule_le_utc",
                table: "rendez_vous");

            migrationBuilder.DropColumn(
                name: "id_utilisateur_annulation",
                table: "rendez_vous");

            migrationBuilder.DropColumn(
                name: "motif_annulation",
                table: "rendez_vous");
        }
    }
}
