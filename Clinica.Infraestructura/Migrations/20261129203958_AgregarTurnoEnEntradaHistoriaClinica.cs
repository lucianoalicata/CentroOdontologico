using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinica.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTurnoEnEntradaHistoriaClinica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TurnoId",
                table: "EntradasHistoriaClinica",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntradasHistoriaClinica_TurnoId",
                table: "EntradasHistoriaClinica",
                column: "TurnoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EntradasHistoriaClinica_TurnoId",
                table: "EntradasHistoriaClinica");

            migrationBuilder.DropColumn(
                name: "TurnoId",
                table: "EntradasHistoriaClinica");
        }
    }
}
