using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Collini.GestioneInterventi.Dal.Migrations
{
    /// <inheritdoc />
    public partial class IndiciPrestazioni : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Quotations_Status",
                schema: "Docs",
                table: "Quotations",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "JobId", "ExpirationDate", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status",
                schema: "Docs",
                table: "Orders",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "JobId", "ExpirationDate", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status",
                schema: "Docs",
                table: "Jobs",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "Number", "ExpirationDate", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_End_Start",
                schema: "Docs",
                table: "Activities",
                columns: new[] { "End", "Start" })
                .Annotation("SqlServer:Include", new[] { "OperatorId", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Status",
                schema: "Docs",
                table: "Activities",
                column: "Status")
                .Annotation("SqlServer:Include", new[] { "JobId", "End", "IsDeleted" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Quotations_Status",
                schema: "Docs",
                table: "Quotations");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status",
                schema: "Docs",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_Status",
                schema: "Docs",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Activities_End_Start",
                schema: "Docs",
                table: "Activities");

            migrationBuilder.DropIndex(
                name: "IX_Activities_Status",
                schema: "Docs",
                table: "Activities");
        }
    }
}
