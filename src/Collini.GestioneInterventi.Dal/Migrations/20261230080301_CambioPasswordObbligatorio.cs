using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Collini.GestioneInterventi.Dal.Migrations
{
    /// <inheritdoc />
    public partial class CambioPasswordObbligatorio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FailedLoginCount",
                schema: "Security",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LockedUntil",
                schema: "Security",
                table: "Users",
                type: "datetimeoffset(3)",
                precision: 3,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                schema: "Security",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                schema: "Security",
                table: "Users",
                keyColumn: "Id",
                keyValue: 1L,
                columns: new[] { "FailedLoginCount", "LockedUntil", "MustChangePassword" },
                values: new object[] { 0, null, false });

            // tutti devono cambiare password e rifare il login.
            // EXEC: nello script idempotente la colonna non esiste ancora quando il blocco viene compilato
            migrationBuilder.Sql("EXEC(N'UPDATE [Security].[Users] SET [MustChangePassword] = 1, [LastActivityAt] = NULL')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedLoginCount",
                schema: "Security",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LockedUntil",
                schema: "Security",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                schema: "Security",
                table: "Users");
        }
    }
}
