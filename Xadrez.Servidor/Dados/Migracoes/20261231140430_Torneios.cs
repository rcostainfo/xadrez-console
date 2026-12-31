using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Xadrez.Servidor.Dados.Migracoes;

/// <inheritdoc />
public partial class _20261231140430_Torneios : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "TorneioId",
            table: "Partidas",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Torneios",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Nome = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Minutos = table.Column<int>(type: "integer", nullable: false),
                Incremento = table.Column<int>(type: "integer", nullable: false),
                ComecaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                TerminaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Torneios", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Inscricoes",
            columns: table => new
            {
                TorneioId = table.Column<int>(type: "integer", nullable: false),
                UsuarioId = table.Column<string>(type: "text", nullable: false),
                CriadaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Pausada = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Inscricoes", x => new { x.TorneioId, x.UsuarioId });
                table.ForeignKey(
                    name: "FK_Inscricoes_AspNetUsers_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Inscricoes_Torneios_TorneioId",
                    column: x => x.TorneioId,
                    principalTable: "Torneios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Partidas_TorneioId",
            table: "Partidas",
            column: "TorneioId");

        migrationBuilder.CreateIndex(
            name: "IX_Inscricoes_UsuarioId",
            table: "Inscricoes",
            column: "UsuarioId");

        migrationBuilder.CreateIndex(
            name: "IX_Torneios_TerminaEm",
            table: "Torneios",
            column: "TerminaEm");

        migrationBuilder.AddForeignKey(
            name: "FK_Partidas_Torneios_TorneioId",
            table: "Partidas",
            column: "TorneioId",
            principalTable: "Torneios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Partidas_Torneios_TorneioId",
            table: "Partidas");

        migrationBuilder.DropTable(
            name: "Inscricoes");

        migrationBuilder.DropTable(
            name: "Torneios");

        migrationBuilder.DropIndex(
            name: "IX_Partidas_TorneioId",
            table: "Partidas");

        migrationBuilder.DropColumn(
            name: "TorneioId",
            table: "Partidas");
    }
}
