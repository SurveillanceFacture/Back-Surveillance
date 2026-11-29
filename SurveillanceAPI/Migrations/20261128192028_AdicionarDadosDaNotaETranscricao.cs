using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarDadosDaNotaETranscricao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ValorJson",
                table: "Divergencia",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Ean",
                table: "Divergencia",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CodigoProduto",
                table: "Divergencia",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Cfop",
                table: "Divergencia",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoSemCorrecao",
                table: "Divergencia",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Transcricao",
                table: "Divergencia",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TranscricaoGeradaPorIa",
                table: "Divergencia",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CnpjEmitente",
                table: "Comparacao",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataEmissaoNota",
                table: "Comparacao",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NumeroNota",
                table: "Comparacao",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Resumo",
                table: "Comparacao",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ResumoGeradoPorIa",
                table: "Comparacao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Serie",
                table: "Comparacao",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorTotalNota",
                table: "Comparacao",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_Comparacao_NumeroNota",
                table: "Comparacao",
                column: "NumeroNota");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Comparacao_NumeroNota",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "Cfop",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "MotivoSemCorrecao",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "Transcricao",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "TranscricaoGeradaPorIa",
                table: "Divergencia");

            migrationBuilder.DropColumn(
                name: "CnpjEmitente",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "DataEmissaoNota",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "NumeroNota",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "Resumo",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "ResumoGeradoPorIa",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "Serie",
                table: "Comparacao");

            migrationBuilder.DropColumn(
                name: "ValorTotalNota",
                table: "Comparacao");

            migrationBuilder.AlterColumn<string>(
                name: "ValorJson",
                table: "Divergencia",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Ean",
                table: "Divergencia",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(14)",
                oldMaxLength: 14,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CodigoProduto",
                table: "Divergencia",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(60)",
                oldMaxLength: 60,
                oldNullable: true);
        }
    }
}
