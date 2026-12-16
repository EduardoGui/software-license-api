using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SoftwareLicense.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBackupEEspelhoLocacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GrupoLocacaoId",
                table: "Equipamentos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroRomaneio",
                table: "Equipamentos",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "UsuarioId",
                table: "EquipamentoAlocacoes",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<bool>(
                name: "Reserva",
                table: "EquipamentoAlocacoes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "GruposLocacao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Titulo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DescricaoLinha = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Ordem = table.Column<int>(type: "integer", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GruposLocacao", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LocacaoLancamentosAvulsos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FornecedorNome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Descricao = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LocacaoLancamentosAvulsos", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Equipamentos_GrupoLocacaoId",
                table: "Equipamentos",
                column: "GrupoLocacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_LocacaoLancamentosAvulsos_FornecedorNome_Data",
                table: "LocacaoLancamentosAvulsos",
                columns: new[] { "FornecedorNome", "Data" });

            migrationBuilder.AddForeignKey(
                name: "FK_Equipamentos_GruposLocacao_GrupoLocacaoId",
                table: "Equipamentos",
                column: "GrupoLocacaoId",
                principalTable: "GruposLocacao",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Equipamentos_GruposLocacao_GrupoLocacaoId",
                table: "Equipamentos");

            migrationBuilder.DropTable(
                name: "GruposLocacao");

            migrationBuilder.DropTable(
                name: "LocacaoLancamentosAvulsos");

            migrationBuilder.DropIndex(
                name: "IX_Equipamentos_GrupoLocacaoId",
                table: "Equipamentos");

            migrationBuilder.DropColumn(
                name: "GrupoLocacaoId",
                table: "Equipamentos");

            migrationBuilder.DropColumn(
                name: "NumeroRomaneio",
                table: "Equipamentos");

            migrationBuilder.DropColumn(
                name: "Reserva",
                table: "EquipamentoAlocacoes");

            migrationBuilder.AlterColumn<int>(
                name: "UsuarioId",
                table: "EquipamentoAlocacoes",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
