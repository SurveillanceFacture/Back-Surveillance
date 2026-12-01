using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class CatalogoProduto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoErp",
                table: "Loja",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CatalogoProduto",
                columns: table => new
                {
                    CatalogoProdutoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ean = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Ncm = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    UnidadeEstoque = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    UnidadeCompra = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Fator = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoProduto", x => x.CatalogoProdutoId);
                    table.ForeignKey(
                        name: "FK_CatalogoProduto_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoProduto_AuditorUsuarioId_Codigo",
                table: "CatalogoProduto",
                columns: new[] { "AuditorUsuarioId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoProduto_AuditorUsuarioId_Ean",
                table: "CatalogoProduto",
                columns: new[] { "AuditorUsuarioId", "Ean" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogoProduto");

            migrationBuilder.DropColumn(
                name: "CodigoErp",
                table: "Loja");
        }
    }
}
