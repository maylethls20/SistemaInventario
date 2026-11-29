using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaInventario.Data.Migrations
{
    /// <inheritdoc />
    public partial class ImagenesProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ImagenVersion",
                table: "Productos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ImagenesProductos",
                columns: table => new
                {
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    Contenido = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    TipoContenido = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImagenesProductos", x => x.ProductoId);
                    table.CheckConstraint("CK_ImagenesProductos_Tamano", "DATALENGTH([Contenido]) BETWEEN 1 AND 2097152");
                    table.CheckConstraint("CK_ImagenesProductos_Tipo", "[TipoContenido] IN ('image/jpeg', 'image/png')");
                    table.ForeignKey(
                        name: "FK_ImagenesProductos_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "ProductoId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImagenesProductos");

            migrationBuilder.DropColumn(
                name: "ImagenVersion",
                table: "Productos");
        }
    }
}
