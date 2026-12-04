using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarRegistroFiscalECustoCatalogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CustoReferencia",
                table: "CatalogoProduto",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "EventoFiscalRegistro",
                columns: table => new
                {
                    EventoFiscalRegistroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(44)", maxLength: 44, nullable: false),
                    TipoEvento = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    DataEvento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Protocolo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CStat = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoFiscalRegistro", x => x.EventoFiscalRegistroId);
                    table.ForeignKey(
                        name: "FK_EventoFiscalRegistro_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotaFiscalRegistro",
                columns: table => new
                {
                    NotaFiscalRegistroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(44)", maxLength: 44, nullable: false),
                    Modelo = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NumeroNota = table.Column<int>(type: "int", nullable: false),
                    Serie = table.Column<int>(type: "int", nullable: false),
                    DataEmissao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Competencia = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    CnpjEmitente = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    NomeEmitente = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CnpjDestinatario = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StatusProtocolo = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    NaoAutorizada = table.Column<bool>(type: "bit", nullable: false),
                    ChaveInvalida = table.Column<bool>(type: "bit", nullable: false),
                    HashXml = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Copias = table.Column<int>(type: "int", nullable: false),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaFiscalRegistro", x => x.NotaFiscalRegistroId);
                    table.ForeignKey(
                        name: "FK_NotaFiscalRegistro_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaFiscalRegistro_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotaFiscalItemRegistro",
                columns: table => new
                {
                    NotaFiscalItemRegistroId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotaFiscalRegistroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroItem = table.Column<int>(type: "int", nullable: false),
                    Ean = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    CodigoProdutoXml = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CodigoProduto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Cfop = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Ncm = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ValorUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    QuantidadeEstoque = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaFiscalItemRegistro", x => x.NotaFiscalItemRegistroId);
                    table.ForeignKey(
                        name: "FK_NotaFiscalItemRegistro_NotaFiscalRegistro_NotaFiscalRegistroId",
                        column: x => x.NotaFiscalRegistroId,
                        principalTable: "NotaFiscalRegistro",
                        principalColumn: "NotaFiscalRegistroId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EventoFiscalRegistro_AuditorUsuarioId_Chave_TipoEvento",
                table: "EventoFiscalRegistro",
                columns: new[] { "AuditorUsuarioId", "Chave", "TipoEvento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalItemRegistro_CodigoProduto",
                table: "NotaFiscalItemRegistro",
                column: "CodigoProduto");

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalItemRegistro_NotaFiscalRegistroId",
                table: "NotaFiscalItemRegistro",
                column: "NotaFiscalRegistroId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalRegistro_AuditorUsuarioId_Competencia_Tipo",
                table: "NotaFiscalRegistro",
                columns: new[] { "AuditorUsuarioId", "Competencia", "Tipo" });

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalRegistro_LojaId_Chave",
                table: "NotaFiscalRegistro",
                columns: new[] { "LojaId", "Chave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventoFiscalRegistro");

            migrationBuilder.DropTable(
                name: "NotaFiscalItemRegistro");

            migrationBuilder.DropTable(
                name: "NotaFiscalRegistro");

            migrationBuilder.DropColumn(
                name: "CustoReferencia",
                table: "CatalogoProduto");
        }
    }
}
