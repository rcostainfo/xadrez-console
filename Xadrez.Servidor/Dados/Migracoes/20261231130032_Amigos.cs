using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xadrez.Servidor.Dados.Migracoes;

/// <inheritdoc />
public partial class _20261231130032_Amigos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ConvidadoId",
            table: "Partidas",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Amizades",
            columns: table => new
            {
                MenorId = table.Column<string>(type: "text", nullable: false),
                MaiorId = table.Column<string>(type: "text", nullable: false),
                AutorId = table.Column<string>(type: "text", nullable: false),
                CriadaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AceitaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Amizades", x => new { x.MenorId, x.MaiorId });
                table.ForeignKey(
                    name: "FK_Amizades_AspNetUsers_MaiorId",
                    column: x => x.MaiorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Amizades_AspNetUsers_MenorId",
                    column: x => x.MenorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Bloqueios",
            columns: table => new
            {
                AutorId = table.Column<string>(type: "text", nullable: false),
                BloqueadoId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bloqueios", x => new { x.AutorId, x.BloqueadoId });
                table.ForeignKey(
                    name: "FK_Bloqueios_AspNetUsers_AutorId",
                    column: x => x.AutorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Bloqueios_AspNetUsers_BloqueadoId",
                    column: x => x.BloqueadoId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Partidas_ConvidadoId",
            table: "Partidas",
            column: "ConvidadoId");

        migrationBuilder.CreateIndex(
            name: "IX_Amizades_MaiorId",
            table: "Amizades",
            column: "MaiorId");

        migrationBuilder.CreateIndex(
            name: "IX_Bloqueios_BloqueadoId",
            table: "Bloqueios",
            column: "BloqueadoId");

        migrationBuilder.AddForeignKey(
            name: "FK_Partidas_AspNetUsers_ConvidadoId",
            table: "Partidas",
            column: "ConvidadoId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Partidas_AspNetUsers_ConvidadoId",
            table: "Partidas");

        migrationBuilder.DropTable(
            name: "Amizades");

        migrationBuilder.DropTable(
            name: "Bloqueios");

        migrationBuilder.DropIndex(
            name: "IX_Partidas_ConvidadoId",
            table: "Partidas");

        migrationBuilder.DropColumn(
            name: "ConvidadoId",
            table: "Partidas");
    }
}
