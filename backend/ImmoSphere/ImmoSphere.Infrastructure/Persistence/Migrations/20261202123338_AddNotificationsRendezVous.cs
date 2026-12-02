using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationsRendezVous : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "notification_rendez_vous",
                columns: table => new
                {
                    id_notification = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_rdv = table.Column<int>(type: "integer", nullable: false),
                    id_destinataire = table.Column<int>(type: "integer", nullable: true),
                    sujet = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contenu = table.Column<string>(type: "text", nullable: false),
                    cree_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    prochaine_tentative_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    envoye_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    tentatives = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    derniere_erreur = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_rendez_vous", x => x.id_notification);
                });

            migrationBuilder.CreateIndex(
                name: "IX_notification_rendez_vous_id_rdv",
                table: "notification_rendez_vous",
                column: "id_rdv");

            migrationBuilder.CreateIndex(
                name: "IX_notification_rendez_vous_prochaine_tentative_utc_id_notific~",
                table: "notification_rendez_vous",
                columns: new[] { "prochaine_tentative_utc", "id_notification" },
                filter: "envoye_le_utc IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notification_rendez_vous");
        }
    }
}
