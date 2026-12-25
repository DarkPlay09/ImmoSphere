using Microsoft.EntityFrameworkCore.Migrations;

namespace ImmoSphere.Infrastructure.Persistence.Migrations;

public partial class AddCheckoutAttempts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE tentative_checkout (
                id uuid PRIMARY KEY,
                initiateur text NOT NULL,
                agence boolean NOT NULL,
                compte_id integer NOT NULL,
                formule_id integer NOT NULL REFERENCES abonnement(id_abonnement),
                montant numeric(10,2) NOT NULL CHECK (montant > 0),
                duree integer NOT NULL CHECK (duree > 0),
                souscription_id integer,
                date_fin_initiale date,
                cree_le timestamptz NOT NULL DEFAULT now(),
                session_stripe text UNIQUE,
                etat text NOT NULL DEFAULT 'attente',
                CHECK ((souscription_id IS NULL) = (date_fin_initiale IS NULL))
            );
            CREATE UNIQUE INDEX uq_checkout_compte_en_attente
                ON tentative_checkout (agence, compte_id) WHERE etat = 'attente';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE tentative_checkout;");
    }
}
