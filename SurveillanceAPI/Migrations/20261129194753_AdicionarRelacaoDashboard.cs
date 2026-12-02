using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarRelacaoDashboard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Cidade",
                table: "Loja",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MetaMensalNotas",
                table: "Loja",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rede",
                table: "Loja",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Uf",
                table: "Loja",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NomeEmitente",
                table: "Comparacao",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cidade",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "MetaMensalNotas",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "Rede",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "Uf",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "NomeEmitente",
                table: "Comparacao");
        }
    }
}
