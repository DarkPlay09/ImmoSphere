using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDemandeModificationRendezVous : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_demande_creation_agence_utilisateur_id_utilisateur",
                table: "demande_creation_agence");

            migrationBuilder.DropPrimaryKey(
                name: "PK_demande_creation_agence",
                table: "demande_creation_agence");

            migrationBuilder.RenameTable(
                name: "demande_creation_agence",
                newName: "DemandesCreationAgence");

            migrationBuilder.RenameColumn(
                name: "nom",
                table: "DemandesCreationAgence",
                newName: "Nom");

            migrationBuilder.RenameColumn(
                name: "id_utilisateur",
                table: "DemandesCreationAgence",
                newName: "UtilisateurId");

            migrationBuilder.RenameColumn(
                name: "id_creation",
                table: "DemandesCreationAgence",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_demande_creation_agence_id_utilisateur",
                table: "DemandesCreationAgence",
                newName: "IX_DemandesCreationAgence_UtilisateurId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DemandesCreationAgence",
                table: "DemandesCreationAgence",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "demande_modification_rendez_vous",
                columns: table => new
                {
                    id_demande_modification = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_rdv = table.Column<int>(type: "integer", nullable: false),
                    id_initiateur = table.Column<int>(type: "integer", nullable: false),
                    id_destinataire = table.Column<int>(type: "integer", nullable: false),
                    id_ancienne_disponibilite = table.Column<int>(type: "integer", nullable: false),
                    id_nouvelle_disponibilite = table.Column<int>(type: "integer", nullable: false),
                    ancienne_date_heure_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ancienne_duree_minutes = table.Column<int>(type: "integer", nullable: false),
                    nouvelle_date_heure_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    nouvelle_duree_minutes = table.Column<int>(type: "integer", nullable: false),
                    cree_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expire_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    traitee_le_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    statut = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_demande_modification_rendez_vous", x => x.id_demande_modification);
                    table.CheckConstraint("CK_demande_modification_creneaux", "id_ancienne_disponibilite <> id_nouvelle_disponibilite");
                    table.CheckConstraint("CK_demande_modification_durees", "ancienne_duree_minutes > 0 AND nouvelle_duree_minutes > 0");
                    table.CheckConstraint("CK_demande_modification_expiration", "expire_le_utc > cree_le_utc");
                    table.CheckConstraint("CK_demande_modification_participants", "id_initiateur <> id_destinataire");
                    table.CheckConstraint("CK_demande_modification_statut", "statut IN (0, 1, 2, 3, 4)");
                    table.CheckConstraint("CK_demande_modification_traitement", "(statut = 0 AND traitee_le_utc IS NULL) OR (statut <> 0 AND traitee_le_utc IS NOT NULL AND traitee_le_utc >= cree_le_utc)");
                    table.ForeignKey(
                        name: "FK_demande_modification_rendez_vous_disponibilite_id_ancienne_~",
                        column: x => x.id_ancienne_disponibilite,
                        principalTable: "disponibilite",
                        principalColumn: "id_disponibilite",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_demande_modification_rendez_vous_disponibilite_id_nouvelle_~",
                        column: x => x.id_nouvelle_disponibilite,
                        principalTable: "disponibilite",
                        principalColumn: "id_disponibilite",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_demande_modification_rendez_vous_rendez_vous_id_rdv",
                        column: x => x.id_rdv,
                        principalTable: "rendez_vous",
                        principalColumn: "id_rdv",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_demande_modification_rendez_vous_utilisateur_id_destinataire",
                        column: x => x.id_destinataire,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_demande_modification_rendez_vous_utilisateur_id_initiateur",
                        column: x => x.id_initiateur,
                        principalTable: "utilisateur",
                        principalColumn: "id_utilisateur",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_demande_modification_expiration",
                table: "demande_modification_rendez_vous",
                column: "expire_le_utc",
                filter: "statut = 0");

            migrationBuilder.CreateIndex(
                name: "IX_demande_modification_rendez_vous_id_ancienne_disponibilite",
                table: "demande_modification_rendez_vous",
                column: "id_ancienne_disponibilite");

            migrationBuilder.CreateIndex(
                name: "IX_demande_modification_rendez_vous_id_destinataire",
                table: "demande_modification_rendez_vous",
                column: "id_destinataire");

            migrationBuilder.CreateIndex(
                name: "IX_demande_modification_rendez_vous_id_initiateur",
                table: "demande_modification_rendez_vous",
                column: "id_initiateur");

            migrationBuilder.CreateIndex(
                name: "UX_demande_modification_creneau_en_attente",
                table: "demande_modification_rendez_vous",
                column: "id_nouvelle_disponibilite",
                unique: true,
                filter: "statut = 0");

            migrationBuilder.CreateIndex(
                name: "UX_demande_modification_rdv_en_attente",
                table: "demande_modification_rendez_vous",
                column: "id_rdv",
                unique: true,
                filter: "statut = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_DemandesCreationAgence_utilisateur_UtilisateurId",
                table: "DemandesCreationAgence",
                column: "UtilisateurId",
                principalTable: "utilisateur",
                principalColumn: "id_utilisateur");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DemandesCreationAgence_utilisateur_UtilisateurId",
                table: "DemandesCreationAgence");

            migrationBuilder.DropTable(
                name: "demande_modification_rendez_vous");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DemandesCreationAgence",
                table: "DemandesCreationAgence");

            migrationBuilder.RenameTable(
                name: "DemandesCreationAgence",
                newName: "demande_creation_agence");

            migrationBuilder.RenameColumn(
                name: "Nom",
                table: "demande_creation_agence",
                newName: "nom");

            migrationBuilder.RenameColumn(
                name: "UtilisateurId",
                table: "demande_creation_agence",
                newName: "id_utilisateur");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "demande_creation_agence",
                newName: "id_creation");

            migrationBuilder.RenameIndex(
                name: "IX_DemandesCreationAgence_UtilisateurId",
                table: "demande_creation_agence",
                newName: "IX_demande_creation_agence_id_utilisateur");

            migrationBuilder.AddPrimaryKey(
                name: "PK_demande_creation_agence",
                table: "demande_creation_agence",
                column: "id_creation");

            migrationBuilder.AddForeignKey(
                name: "FK_demande_creation_agence_utilisateur_id_utilisateur",
                table: "demande_creation_agence",
                column: "id_utilisateur",
                principalTable: "utilisateur",
                principalColumn: "id_utilisateur",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
