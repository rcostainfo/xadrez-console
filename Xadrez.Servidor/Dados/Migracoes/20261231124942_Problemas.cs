using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xadrez.Servidor.Dados.Migracoes;

/// <inheritdoc />
public partial class _20261231124942_Problemas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Problemas",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                Fen = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Lances = table.Column<string>(type: "text", nullable: false),
                Valor = table.Column<int>(type: "integer", nullable: false),
                Desvio = table.Column<int>(type: "integer", nullable: false),
                Temas = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Problemas", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ProblemasFeitos",
            columns: table => new
            {
                UsuarioId = table.Column<string>(type: "text", nullable: false),
                ProblemaId = table.Column<string>(type: "character varying(10)", nullable: false),
                Acertou = table.Column<bool>(type: "boolean", nullable: false),
                FeitoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProblemasFeitos", x => new { x.UsuarioId, x.ProblemaId });
                table.ForeignKey(
                    name: "FK_ProblemasFeitos_AspNetUsers_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ProblemasFeitos_Problemas_ProblemaId",
                    column: x => x.ProblemaId,
                    principalTable: "Problemas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Treinos",
            columns: table => new
            {
                UsuarioId = table.Column<string>(type: "text", nullable: false),
                Valor = table.Column<double>(type: "double precision", nullable: false),
                Desvio = table.Column<double>(type: "double precision", nullable: false),
                Volatilidade = table.Column<double>(type: "double precision", nullable: false),
                Acertos = table.Column<int>(type: "integer", nullable: false),
                Erros = table.Column<int>(type: "integer", nullable: false),
                AtualizadoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ProblemaId = table.Column<string>(type: "character varying(10)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Treinos", x => x.UsuarioId);
                table.ForeignKey(
                    name: "FK_Treinos_AspNetUsers_UsuarioId",
                    column: x => x.UsuarioId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Treinos_Problemas_ProblemaId",
                    column: x => x.ProblemaId,
                    principalTable: "Problemas",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProblemasFeitos_ProblemaId",
            table: "ProblemasFeitos",
            column: "ProblemaId");

        migrationBuilder.CreateIndex(
            name: "IX_Treinos_ProblemaId",
            table: "Treinos",
            column: "ProblemaId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProblemasFeitos");

        migrationBuilder.DropTable(
            name: "Treinos");

        migrationBuilder.DropTable(
            name: "Problemas");
    }
}
