using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDemandesProEtConditionsUtilisation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodePostal",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateDemandeUtc",
                table: "DemandesCreationAgence",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Localite",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroBce",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "decision_demande_pro",
                columns: table => new
                {
                    id_decision_demande_pro = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    type_demande = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reference = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    id_demandeur = table.Column<int>(type: "integer", nullable: true),
                    entite_nom = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    localite = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    code_postal = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    date_demande_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    motif = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    date_decision_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    id_admin = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decision_demande_pro", x => x.id_decision_demande_pro);
                    table.ForeignKey(
                        name: "FK_decision_demande_pro_utilisateur_id_admin",
                        column: x => x.id_admin,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_decision_demande_pro_utilisateur_id_demandeur",
                        column: x => x.id_demandeur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "justificatif_demande_pro",
                columns: table => new
                {
                    id_justificatif_demande_pro = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    type_demande = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reference = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    nom_fichier = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    type_contenu = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    taille = table.Column<long>(type: "bigint", nullable: false),
                    contenu = table.Column<byte[]>(type: "bytea", nullable: false),
                    date_depot_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_justificatif_demande_pro", x => x.id_justificatif_demande_pro);
                });

            migrationBuilder.CreateTable(
                name: "version_conditions_utilisation",
                columns: table => new
                {
                    id_version_conditions_utilisation = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date_creation_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_modification_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date_publication_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    id_auteur = table.Column<int>(type: "integer", nullable: true),
                    id_publie_par = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_version_conditions_utilisation", x => x.id_version_conditions_utilisation);
                    table.ForeignKey(
                        name: "FK_version_conditions_utilisation_utilisateur_id_auteur",
                        column: x => x.id_auteur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_version_conditions_utilisation_utilisateur_id_publie_par",
                        column: x => x.id_publie_par,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "traduction_conditions_utilisation",
                columns: table => new
                {
                    id_version_conditions_utilisation = table.Column<int>(type: "integer", nullable: false),
                    code_langue = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    contenu = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_traduction_conditions_utilisation", x => new { x.id_version_conditions_utilisation, x.code_langue });
                    table.ForeignKey(
                        name: "FK_traduction_conditions_utilisation_version_conditions_utilis~",
                        column: x => x.id_version_conditions_utilisation,
                        principalTable: "version_conditions_utilisation",
                        principalColumn: "id_version_conditions_utilisation",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_decision_demande_pro_id_admin",
                table: "decision_demande_pro",
                column: "id_admin");

            migrationBuilder.CreateIndex(
                name: "IX_decision_demande_pro_id_demandeur",
                table: "decision_demande_pro",
                column: "id_demandeur");

            migrationBuilder.CreateIndex(
                name: "IX_decision_demande_pro_statut_date_decision_utc",
                table: "decision_demande_pro",
                columns: new[] { "statut", "date_decision_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_decision_demande_pro_type_demande_reference",
                table: "decision_demande_pro",
                columns: new[] { "type_demande", "reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_justificatif_demande_pro_type_demande_reference",
                table: "justificatif_demande_pro",
                columns: new[] { "type_demande", "reference" });

            migrationBuilder.CreateIndex(
                name: "IX_version_conditions_utilisation_date_publication_utc",
                table: "version_conditions_utilisation",
                column: "date_publication_utc");

            migrationBuilder.CreateIndex(
                name: "IX_version_conditions_utilisation_id_auteur",
                table: "version_conditions_utilisation",
                column: "id_auteur");

            migrationBuilder.CreateIndex(
                name: "IX_version_conditions_utilisation_id_publie_par",
                table: "version_conditions_utilisation",
                column: "id_publie_par");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "decision_demande_pro");

            migrationBuilder.DropTable(
                name: "justificatif_demande_pro");

            migrationBuilder.DropTable(
                name: "traduction_conditions_utilisation");

            migrationBuilder.DropTable(
                name: "version_conditions_utilisation");

            migrationBuilder.DropColumn(
                name: "CodePostal",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "DateDemandeUtc",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "Localite",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "NumeroBce",
                table: "DemandesCreationAgence");
        }
    }
}
