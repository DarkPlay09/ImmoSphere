using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ImmoSphere.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAgencyRequestContact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ConditionsAccepteesUtc",
                table: "DemandesCreationAgence",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Numero",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rue",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telephone",
                table: "DemandesCreationAgence",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConditionsAccepteesUtc",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "Numero",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "Rue",
                table: "DemandesCreationAgence");

            migrationBuilder.DropColumn(
                name: "Telephone",
                table: "DemandesCreationAgence");
        }
    }
}
