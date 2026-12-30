using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xadrez.Servidor.Dados.Migracoes;

/// <inheritdoc />
public partial class _20261230222141_Ranking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "Ranqueada",
            table: "Partidas",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "RatingBrancas",
            table: "Partidas",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "RatingPretas",
            table: "Partidas",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "VariacaoBrancas",
            table: "Partidas",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "VariacaoPretas",
            table: "Partidas",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Ratings",
            columns: table => new
            {
                UsuarioId = table.Column<string>(type: "text", nullable: false),
                Categoria = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                Valor = table.Column<double>(type: "double precision", nullable: false),
                Desvio = table.Column<double>(type: "double precision", nullable: false),
                Volatilidade = table.Column<double>(type: "double precision", nullable: false),
                Vitorias = table.Column<int>(type: "integer", nullable: false),
                Empates = table.Column<int>(type: "integer", nullable: false),
                Derrotas = table.Column<int>(type: "integer", nullable: false),
                AtualizadoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Ratings", x => new { x.UsuarioId, x.Categoria });
                table.ForeignKey(
                    name: "FK_Ratings_AspNetUsers_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Ratings_Categoria_Valor",
            table: "Ratings",
            columns: new[] { "Categoria", "Valor" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Ratings");

        migrationBuilder.DropColumn(
            name: "Ranqueada",
            table: "Partidas");

        migrationBuilder.DropColumn(
            name: "RatingBrancas",
            table: "Partidas");

        migrationBuilder.DropColumn(
            name: "RatingPretas",
            table: "Partidas");

        migrationBuilder.DropColumn(
            name: "VariacaoBrancas",
            table: "Partidas");

        migrationBuilder.DropColumn(
            name: "VariacaoPretas",
            table: "Partidas");
    }
}
