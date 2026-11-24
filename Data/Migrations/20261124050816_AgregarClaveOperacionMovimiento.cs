using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaInventario.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarClaveOperacionMovimiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ClaveOperacion",
                table: "Movimientos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_ClaveOperacion",
                table: "Movimientos",
                column: "ClaveOperacion",
                unique: true,
                filter: "[ClaveOperacion] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Movimientos_ClaveOperacion",
                table: "Movimientos");

            migrationBuilder.DropColumn(
                name: "ClaveOperacion",
                table: "Movimientos");
        }
    }
}
