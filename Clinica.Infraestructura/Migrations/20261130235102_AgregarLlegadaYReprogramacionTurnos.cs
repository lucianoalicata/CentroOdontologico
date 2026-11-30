using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinica.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarLlegadaYReprogramacionTurnos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "HoraLlegada",
                table: "Turnos",
                type: "time(6)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReprogramadoATurnoId",
                table: "Turnos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TurnoOriginalId",
                table: "Turnos",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Turnos_ReprogramadoATurnoId",
                table: "Turnos",
                column: "ReprogramadoATurnoId");

            migrationBuilder.CreateIndex(
                name: "IX_Turnos_TurnoOriginalId",
                table: "Turnos",
                column: "TurnoOriginalId");

            migrationBuilder.AddForeignKey(
                name: "FK_Turnos_Turnos_ReprogramadoATurnoId",
                table: "Turnos",
                column: "ReprogramadoATurnoId",
                principalTable: "Turnos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Turnos_Turnos_TurnoOriginalId",
                table: "Turnos",
                column: "TurnoOriginalId",
                principalTable: "Turnos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Turnos_Turnos_ReprogramadoATurnoId",
                table: "Turnos");

            migrationBuilder.DropForeignKey(
                name: "FK_Turnos_Turnos_TurnoOriginalId",
                table: "Turnos");

            migrationBuilder.DropIndex(
                name: "IX_Turnos_ReprogramadoATurnoId",
                table: "Turnos");

            migrationBuilder.DropIndex(
                name: "IX_Turnos_TurnoOriginalId",
                table: "Turnos");

            migrationBuilder.DropColumn(
                name: "HoraLlegada",
                table: "Turnos");

            migrationBuilder.DropColumn(
                name: "ReprogramadoATurnoId",
                table: "Turnos");

            migrationBuilder.DropColumn(
                name: "TurnoOriginalId",
                table: "Turnos");
        }
    }
}
