using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddIdSequences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "ComparacaoIdSeq",
                incrementBy: 10);

            migrationBuilder.CreateSequence(
                name: "DivergenciaIdSeq",
                incrementBy: 10);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "ComparacaoIdSeq");

            migrationBuilder.DropSequence(
                name: "DivergenciaIdSeq");
        }
    }
}
