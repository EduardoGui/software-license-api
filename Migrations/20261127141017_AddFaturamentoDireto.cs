using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SoftwareLicense.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFaturamentoDireto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FaturamentosDiretos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContratoId = table.Column<int>(type: "integer", nullable: false),
                    ContratoItemId = table.Column<int>(type: "integer", nullable: true),
                    AditivoItemId = table.Column<int>(type: "integer", nullable: true),
                    FornecedorNome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    NumeroNota = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DataEmissao = table.Column<DateOnly>(type: "date", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaturamentosDiretos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FaturamentosDiretos_AditivoItens_AditivoItemId",
                        column: x => x.AditivoItemId,
                        principalTable: "AditivoItens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaturamentosDiretos_ContratoItens_ContratoItemId",
                        column: x => x.ContratoItemId,
                        principalTable: "ContratoItens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaturamentosDiretos_Contratos_ContratoId",
                        column: x => x.ContratoId,
                        principalTable: "Contratos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FaturamentosDiretos_AditivoItemId",
                table: "FaturamentosDiretos",
                column: "AditivoItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FaturamentosDiretos_ContratoId",
                table: "FaturamentosDiretos",
                column: "ContratoId");

            migrationBuilder.CreateIndex(
                name: "IX_FaturamentosDiretos_ContratoItemId",
                table: "FaturamentosDiretos",
                column: "ContratoItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FaturamentosDiretos");
        }
    }
}
