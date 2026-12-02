using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAnnonceDraftPublicationWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_bien_utilisateur_id_utilisateur_publication",
                table: "bien");

            // Refuser toute conversion ambigue plutôt que de remplacer des clés
            // étrangères par 0 ou de perdre silencieusement des données.
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM bien
                        WHERE id_utilisateur_publication IS NULL
                    ) THEN
                        RAISE EXCEPTION
                            'Migration impossible : certains biens n''ont aucun annonceur.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM bien
                        WHERE id_type IS NULL
                           OR id_transaction IS NULL
                    ) THEN
                        RAISE EXCEPTION
                            'Migration impossible : certains biens n''ont pas de type ou de transaction.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM bien
                        WHERE char_length(titre) > 150
                    ) THEN
                        RAISE EXCEPTION
                            'Migration impossible : certains titres dépassent 150 caractères.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM bien
                        WHERE prix <= 0
                           OR surface_hab <= 0
                           OR surface_jard <= 0
                           OR surface_terrain <= 0
                           OR surface_terrasse <= 0
                    ) THEN
                        RAISE EXCEPTION
                            'Migration impossible : certains prix ou certaines surfaces ne sont pas strictement positifs.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM bien
                        WHERE est_visible IS TRUE
                          AND est_brouillon IS TRUE
                    ) THEN
                        RAISE EXCEPTION
                            'Migration impossible : certains biens sont à la fois visibles et en brouillon.';
                    END IF;
                END $$;
                """);

            // L'ancien utilisateur de publication représente l'annonceur actuel :
            // la colonne et son index sont renommés afin de conserver les valeurs.
            migrationBuilder.RenameColumn(
                name: "id_utilisateur_publication",
                table: "bien",
                newName: "id_annonceur");

            migrationBuilder.RenameIndex(
                name: "IX_bien_id_utilisateur_publication",
                table: "bien",
                newName: "IX_bien_id_annonceur");

            migrationBuilder.AlterColumn<string>(
                name: "titre",
                table: "bien",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<int>(
                name: "id_type",
                table: "bien",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "id_transaction",
                table: "bien",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "id_annonceur",
                table: "bien",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "date_publication",
                table: "bien",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "statut_publication",
                table: "bien",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            // Convertir les deux anciens indicateurs en un statut unique avant
            // de supprimer les colonnes historiques.
            migrationBuilder.Sql(
                """
                UPDATE bien
                SET statut_publication = CASE
                    WHEN est_brouillon IS TRUE THEN 'Brouillon'
                    WHEN est_visible IS TRUE THEN 'Publiee'
                    ELSE 'Retiree'
                END;
                """);

            // Aucune date historique n'existe dans l'ancien schéma. La date de
            // migration devient donc la date technique des annonces déjà publiées.
            migrationBuilder.Sql(
                """
                UPDATE bien
                SET date_publication = CURRENT_TIMESTAMP
                WHERE statut_publication = 'Publiee';
                """);

            migrationBuilder.AlterColumn<string>(
                name: "statut_publication",
                table: "bien",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Brouillon",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "est_brouillon",
                table: "bien");

            migrationBuilder.DropColumn(
                name: "est_visible",
                table: "bien");

            migrationBuilder.AddCheckConstraint(
                name: "CK_bien_annonce_publiee_datee",
                table: "bien",
                sql: "statut_publication <> 'Publiee'\r\nOR date_publication IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_bien_statut_publication",
                table: "bien",
                sql: "statut_publication IN (\r\n    'Brouillon',\r\n    'Publiee',\r\n    'Retiree',\r\n    'RetireeParModeration'\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_bien_valeurs_positives",
                table: "bien",
                sql: "(prix IS NULL OR prix > 0)\r\nAND (surface_hab IS NULL OR surface_hab > 0)\r\nAND (surface_jard IS NULL OR surface_jard > 0)\r\nAND (surface_terrain IS NULL OR surface_terrain > 0)\r\nAND (surface_terrasse IS NULL OR surface_terrasse > 0)");

            migrationBuilder.AddForeignKey(
                name: "FK_bien_utilisateur_id_annonceur",
                table: "bien",
                column: "id_annonceur",
                principalTable: "utilisateur",
                principalColumn: "id_utilisateur",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_bien_utilisateur_id_annonceur",
                table: "bien");

            migrationBuilder.DropCheckConstraint(
                name: "CK_bien_annonce_publiee_datee",
                table: "bien");

            migrationBuilder.DropCheckConstraint(
                name: "CK_bien_statut_publication",
                table: "bien");

            migrationBuilder.DropCheckConstraint(
                name: "CK_bien_valeurs_positives",
                table: "bien");

            migrationBuilder.AddColumn<bool>(
                name: "est_brouillon",
                table: "bien",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_visible",
                table: "bien",
                type: "boolean",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE bien
                SET est_brouillon = (statut_publication = 'Brouillon'),
                    est_visible = (statut_publication = 'Publiee');
                """);

            migrationBuilder.DropColumn(
                name: "date_publication",
                table: "bien");

            migrationBuilder.DropColumn(
                name: "statut_publication",
                table: "bien");

            // Un brouillon créé avec le nouveau modèle peut ne pas avoir de
            // titre. L'ancien schéma l'exigeait ; une chaîne vide permet le retour.
            migrationBuilder.Sql(
                """
                UPDATE bien
                SET titre = ''
                WHERE titre IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "titre",
                table: "bien",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "id_type",
                table: "bien",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "id_transaction",
                table: "bien",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "id_annonceur",
                table: "bien",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.RenameColumn(
                name: "id_annonceur",
                table: "bien",
                newName: "id_utilisateur_publication");

            migrationBuilder.RenameIndex(
                name: "IX_bien_id_annonceur",
                table: "bien",
                newName: "IX_bien_id_utilisateur_publication");

            migrationBuilder.AddForeignKey(
                name: "FK_bien_utilisateur_id_utilisateur_publication",
                table: "bien",
                column: "id_utilisateur_publication",
                principalTable: "utilisateur",
                principalColumn: "id_utilisateur",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
