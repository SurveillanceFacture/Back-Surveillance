using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarImpactoNaDivergencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CatalogoProduto_Usuario_AuditorUsuarioId",
                table: "CatalogoProduto");

            migrationBuilder.RenameColumn(
                name: "AuditorUsuarioId",
                table: "CatalogoProduto",
                newName: "LojaId");

            migrationBuilder.RenameIndex(
                name: "IX_CatalogoProduto_AuditorUsuarioId_Ean",
                table: "CatalogoProduto",
                newName: "IX_CatalogoProduto_LojaId_Ean");

            migrationBuilder.RenameIndex(
                name: "IX_CatalogoProduto_AuditorUsuarioId_Codigo",
                table: "CatalogoProduto",
                newName: "IX_CatalogoProduto_LojaId_Codigo");

            migrationBuilder.AddColumn<DateTime>(
                name: "FotoAtualizadaEm",
                table: "Usuario",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ImpactoFinanceiro",
                table: "Divergencia",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ImpactoUnidades",
                table: "Divergencia",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PorQueImporta",
                table: "Divergencia",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "Divergencia",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Categoria",
                table: "CatalogoProduto",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "PrecoVenda",
                table: "CatalogoProduto",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "EstoqueInicial",
                columns: table => new
                {
                    EstoqueInicialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DataReferencia = table.Column<DateOnly>(type: "date", nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TotalItens = table.Column<int>(type: "int", nullable: false),
                    EnviadoPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstoqueInicial", x => x.EstoqueInicialId);
                    table.ForeignKey(
                        name: "FK_EstoqueInicial_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EstoqueInicial_Usuario_EnviadoPorUsuarioId",
                        column: x => x.EnviadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioFoto",
                columns: table => new
                {
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Conteudo = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioFoto", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_UsuarioFoto_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EstoqueInicialItem",
                columns: table => new
                {
                    EstoqueInicialItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstoqueInicialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoProduto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstoqueInicialItem", x => x.EstoqueInicialItemId);
                    table.ForeignKey(
                        name: "FK_EstoqueInicialItem_EstoqueInicial_EstoqueInicialId",
                        column: x => x.EstoqueInicialId,
                        principalTable: "EstoqueInicial",
                        principalColumn: "EstoqueInicialId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Divergencia_Tipo",
                table: "Divergencia",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_EstoqueInicial_EnviadoPorUsuarioId",
                table: "EstoqueInicial",
                column: "EnviadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EstoqueInicial_LojaId_DataReferencia",
                table: "EstoqueInicial",
                columns: new[] { "LojaId", "DataReferencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EstoqueInicialItem_EstoqueInicialId_CodigoProduto",
                table: "EstoqueInicialItem",
                columns: new[] { "EstoqueInicialId", "CodigoProduto" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CatalogoProduto_Loja_LojaId",
                table: "CatalogoProduto",
                column: "LojaId",
                principalTable: "Loja",
                principalColumn: "LojaId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CatalogoProduto_Loja_LojaId",
                table: "CatalogoProduto");

            migrationBuilder.DropTable(
                name: "EstoqueInicialItem");

            migrationBuilder.DropTable(
                name: "UsuarioFoto");

            migrationBuilder.DropTable(
                name: "EstoqueInicial");

            migrationBuilder.DropIndex(
                name: "IX_Divergencia_Tipo",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "FotoAtualizadaEm",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "ImpactoFinanceiro",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "ImpactoUnidades",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "PorQueImporta",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "Categoria",
                table: "CatalogoProduto");

            migrationBuilder.DropColumn(
                name: "PrecoVenda",
                table: "CatalogoProduto");

            migrationBuilder.RenameColumn(
                name: "LojaId",
                table: "CatalogoProduto",
                newName: "AuditorUsuarioId");

            migrationBuilder.RenameIndex(
                name: "IX_CatalogoProduto_LojaId_Ean",
                table: "CatalogoProduto",
                newName: "IX_CatalogoProduto_AuditorUsuarioId_Ean");

            migrationBuilder.RenameIndex(
                name: "IX_CatalogoProduto_LojaId_Codigo",
                table: "CatalogoProduto",
                newName: "IX_CatalogoProduto_AuditorUsuarioId_Codigo");

            migrationBuilder.AddForeignKey(
                name: "FK_CatalogoProduto_Usuario_AuditorUsuarioId",
                table: "CatalogoProduto",
                column: "AuditorUsuarioId",
                principalTable: "Usuario",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
