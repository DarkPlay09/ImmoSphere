using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddModerationAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "date_inscription",
                table: "utilisateur",
                type: "timestamp with time zone",
                nullable: true,
                defaultValueSql: "now()");

            migrationBuilder.CreateTable(
                name: "avertissement_utilisateur",
                columns: table => new
                {
                    id_avertissement_utilisateur = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    id_admin = table.Column<int>(type: "integer", nullable: true),
                    message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    date_envoi_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_avertissement_utilisateur", x => x.id_avertissement_utilisateur);
                    table.ForeignKey(
                        name: "FK_avertissement_utilisateur_utilisateur_id_admin",
                        column: x => x.id_admin,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_avertissement_utilisateur_utilisateur_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "decision_moderation_avis",
                columns: table => new
                {
                    id_decision_moderation_avis = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_avis = table.Column<int>(type: "integer", nullable: false),
                    auteur_prenom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    auteur_nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    auteur_role = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    est_acheteur_verifie = table.Column<bool>(type: "boolean", nullable: false),
                    profil_evalue_nom = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    profil_evalue_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    note = table.Column<int>(type: "integer", nullable: false),
                    commentaire = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    date_publication_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    motif_principal = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nombre_signalements = table.Column<int>(type: "integer", nullable: false),
                    dernier_signalement_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    motif_decision = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    date_traitement_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    id_admin = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decision_moderation_avis", x => x.id_decision_moderation_avis);
                    table.ForeignKey(
                        name: "FK_decision_moderation_avis_utilisateur_id_admin",
                        column: x => x.id_admin,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "signalement_bien",
                columns: table => new
                {
                    id_signalement_bien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_bien = table.Column<int>(type: "integer", nullable: false),
                    id_utilisateur_auteur = table.Column<int>(type: "integer", nullable: true),
                    motif = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    commentaire = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    date_signalement = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    statut = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "EN_ATTENTE"),
                    motif_decision = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    date_traitement_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    id_admin = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_signalement_bien", x => x.id_signalement_bien);
                    table.ForeignKey(
                        name: "FK_signalement_bien_bien_id_bien",
                        column: x => x.id_bien,
                        principalTable: "bien",
                        principalColumn: "id_bien",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_signalement_bien_utilisateur_id_admin",
                        column: x => x.id_admin,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_signalement_bien_utilisateur_id_utilisateur_auteur",
                        column: x => x.id_utilisateur_auteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "signalement_utilisateur",
                columns: table => new
                {
                    id_signalement_utilisateur = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_utilisateur_signale = table.Column<int>(type: "integer", nullable: false),
                    id_utilisateur_auteur = table.Column<int>(type: "integer", nullable: true),
                    motif = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    commentaire = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    date_signalement = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    statut = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "EN_ATTENTE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_signalement_utilisateur", x => x.id_signalement_utilisateur);
                    table.ForeignKey(
                        name: "FK_signalement_utilisateur_utilisateur_id_utilisateur_auteur",
                        column: x => x.id_utilisateur_auteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_signalement_utilisateur_utilisateur_id_utilisateur_signale",
                        column: x => x.id_utilisateur_signale,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "suspension_utilisateur",
                columns: table => new
                {
                    id_suspension_utilisateur = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_utilisateur = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motif = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    date_debut_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_fin_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    date_levee_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    id_admin = table.Column<int>(type: "integer", nullable: true),
                    id_admin_levee = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suspension_utilisateur", x => x.id_suspension_utilisateur);
                    table.ForeignKey(
                        name: "FK_suspension_utilisateur_utilisateur_id_admin",
                        column: x => x.id_admin,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_suspension_utilisateur_utilisateur_id_admin_levee",
                        column: x => x.id_admin_levee,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_suspension_utilisateur_utilisateur_id_utilisateur",
                        column: x => x.id_utilisateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_avertissement_utilisateur_id_admin",
                table: "avertissement_utilisateur",
                column: "id_admin");

            migrationBuilder.CreateIndex(
                name: "IX_avertissement_utilisateur_id_utilisateur_date_envoi_utc",
                table: "avertissement_utilisateur",
                columns: new[] { "id_utilisateur", "date_envoi_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_decision_moderation_avis_date_traitement_utc",
                table: "decision_moderation_avis",
                column: "date_traitement_utc");

            migrationBuilder.CreateIndex(
                name: "IX_decision_moderation_avis_id_admin",
                table: "decision_moderation_avis",
                column: "id_admin");

            migrationBuilder.CreateIndex(
                name: "IX_decision_moderation_avis_id_avis",
                table: "decision_moderation_avis",
                column: "id_avis",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_signalement_bien_id_admin",
                table: "signalement_bien",
                column: "id_admin");

            migrationBuilder.CreateIndex(
                name: "IX_signalement_bien_id_bien_statut",
                table: "signalement_bien",
                columns: new[] { "id_bien", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_signalement_bien_id_utilisateur_auteur",
                table: "signalement_bien",
                column: "id_utilisateur_auteur");

            migrationBuilder.CreateIndex(
                name: "IX_signalement_bien_statut_date_signalement",
                table: "signalement_bien",
                columns: new[] { "statut", "date_signalement" });

            migrationBuilder.CreateIndex(
                name: "IX_signalement_utilisateur_id_utilisateur_auteur",
                table: "signalement_utilisateur",
                column: "id_utilisateur_auteur");

            migrationBuilder.CreateIndex(
                name: "IX_signalement_utilisateur_id_utilisateur_signale_statut",
                table: "signalement_utilisateur",
                columns: new[] { "id_utilisateur_signale", "statut" });

            migrationBuilder.CreateIndex(
                name: "IX_signalement_utilisateur_statut_date_signalement",
                table: "signalement_utilisateur",
                columns: new[] { "statut", "date_signalement" });

            migrationBuilder.CreateIndex(
                name: "IX_suspension_utilisateur_id_admin",
                table: "suspension_utilisateur",
                column: "id_admin");

            migrationBuilder.CreateIndex(
                name: "IX_suspension_utilisateur_id_admin_levee",
                table: "suspension_utilisateur",
                column: "id_admin_levee");

            migrationBuilder.CreateIndex(
                name: "IX_suspension_utilisateur_id_utilisateur_date_levee_utc_date_f~",
                table: "suspension_utilisateur",
                columns: new[] { "id_utilisateur", "date_levee_utc", "date_fin_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "avertissement_utilisateur");

            migrationBuilder.DropTable(
                name: "decision_moderation_avis");

            migrationBuilder.DropTable(
                name: "signalement_bien");

            migrationBuilder.DropTable(
                name: "signalement_utilisateur");

            migrationBuilder.DropTable(
                name: "suspension_utilisateur");

            migrationBuilder.DropColumn(
                name: "date_inscription",
                table: "utilisateur");
        }
    }
}
