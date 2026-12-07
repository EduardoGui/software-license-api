using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoftwareLicense.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUaTipoInsumoObraUau : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InsumoUau",
                table: "UnidadesOrcamentarias",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObraUau",
                table: "UnidadesOrcamentarias",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "UnidadesOrcamentarias",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InsumoUau",
                table: "UnidadesOrcamentarias");

            migrationBuilder.DropColumn(
                name: "ObraUau",
                table: "UnidadesOrcamentarias");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "UnidadesOrcamentarias");
        }
    }
}
