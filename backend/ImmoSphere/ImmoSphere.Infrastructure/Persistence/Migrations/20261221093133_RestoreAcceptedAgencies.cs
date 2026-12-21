using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RestoreAcceptedAgencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $repair$
                DECLARE
                    req record;
                    agency_id integer;
                BEGIN
                    FOR req IN
                        SELECT d.*, u.identity_user_id, manager."Id" AS manager_id,
                               count(*) OVER (PARTITION BY d."UtilisateurId") AS by_agent,
                               count(*) OVER (PARTITION BY d."NumeroBce") AS by_bce
                        FROM "DemandesCreationAgence" d
                        JOIN decision_demande_pro dec ON dec.reference = d."Id"::text
                            AND dec.type_demande = 'agence' AND dec.statut = 'ACCEPTEE'
                            AND dec.id_demandeur = d."UtilisateurId"
                        JOIN utilisateur u ON u.id_utilisateur = d."UtilisateurId"
                        JOIN "AspNetRoles" manager ON manager."Name" = 'Agent gestionnaire'
                        WHERE d."ConditionsAccepteesUtc" IS NOT NULL AND u.id_agence IS NULL
                            AND d."NumeroBce" ~ '^[01][0-9]{9}$'
                            AND NOT EXISTS (SELECT FROM agence_administrateur aa WHERE aa.id_utilisateur = u.id_utilisateur)
                            AND NOT EXISTS (SELECT FROM agence a WHERE regexp_replace(a.bce, '[^0-9]', '', 'g') = d."NumeroBce")
                            AND EXISTS (
                                SELECT FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                                WHERE ur."UserId" = u.identity_user_id AND r."Name" IN ('Agent immobilier', 'Agent gestionnaire'))
                    LOOP
                        -- Les demandes ambiguës nécessitent une vérification manuelle.
                        IF req.by_agent <> 1 OR req.by_bce <> 1 THEN CONTINUE; END IF;
                        INSERT INTO agence (nom, description, bce, rue, numero, code_postal, localite, mail, numero_tel)
                        VALUES (req."Nom", req."Description", req."NumeroBce", req."Rue", req."Numero",
                                req."CodePostal", req."Localite", req."Email", req."Telephone")
                        RETURNING id_agence INTO agency_id;

                        UPDATE utilisateur SET id_agence = agency_id, numero_entreprise = req."NumeroBce"
                        WHERE id_utilisateur = req."UtilisateurId";
                        INSERT INTO agence_administrateur (id_agence, id_utilisateur) VALUES (agency_id, req."UtilisateurId");
                        INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
                        VALUES (req.identity_user_id, req.manager_id) ON CONFLICT DO NOTHING;
                    END LOOP;
                END $repair$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Préserver les agences et leurs données en cas de retour en arrière.
        }
    }
}
