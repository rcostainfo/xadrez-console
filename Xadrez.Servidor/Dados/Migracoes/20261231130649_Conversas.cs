using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Xadrez.Servidor.Dados.Migracoes;

/// <inheritdoc />
public partial class _20261231130649_Conversas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Denuncias_Partidas_PartidaId",
            table: "Denuncias");

        migrationBuilder.AlterColumn<string>(
            name: "PartidaId",
            table: "Denuncias",
            type: "character varying(12)",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(12)");

        migrationBuilder.AddColumn<string>(
            name: "Trecho",
            table: "Denuncias",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Mensagens",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                AutorId = table.Column<string>(type: "text", nullable: false),
                ParaId = table.Column<string>(type: "text", nullable: false),
                Texto = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                EnviadaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Lida = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Mensagens", x => x.Id);
                table.ForeignKey(
                    name: "FK_Mensagens_AspNetUsers_AutorId",
                    column: x => x.AutorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Mensagens_AspNetUsers_ParaId",
                    column: x => x.ParaId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Mensagens_AutorId_EnviadaEm",
            table: "Mensagens",
            columns: new[] { "AutorId", "EnviadaEm" });

        migrationBuilder.CreateIndex(
            name: "IX_Mensagens_AutorId_ParaId_Id",
            table: "Mensagens",
            columns: new[] { "AutorId", "ParaId", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Mensagens_ParaId",
            table: "Mensagens",
            column: "ParaId",
            filter: "NOT \"Lida\"");

        migrationBuilder.AddForeignKey(
            name: "FK_Denuncias_Partidas_PartidaId",
            table: "Denuncias",
            column: "PartidaId",
            principalTable: "Partidas",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Denuncias_Partidas_PartidaId",
            table: "Denuncias");

        migrationBuilder.DropTable(
            name: "Mensagens");

        migrationBuilder.DropColumn(
            name: "Trecho",
            table: "Denuncias");

        migrationBuilder.AlterColumn<string>(
            name: "PartidaId",
            table: "Denuncias",
            type: "character varying(12)",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(12)",
            oldNullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Denuncias_Partidas_PartidaId",
            table: "Denuncias",
            column: "PartidaId",
            principalTable: "Partidas",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
