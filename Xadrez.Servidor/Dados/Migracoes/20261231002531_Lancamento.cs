using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Xadrez.Servidor.Dados.Migracoes;

/// <inheritdoc />
public partial class _20261231002531_Lancamento : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ExcluidoEm",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "Moderador",
            table: "AspNetUsers",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "MotivoDaSuspensao",
            table: "AspNetUsers",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "RevisadoEm",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "SuspensoEm",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Analises",
            columns: table => new
            {
                PartidaId = table.Column<string>(type: "character varying(12)", nullable: false),
                FeitaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                BrancasLances = table.Column<int>(type: "integer", nullable: false),
                BrancasPerda = table.Column<int>(type: "integer", nullable: false),
                BrancasAcertos = table.Column<int>(type: "integer", nullable: false),
                PretasLances = table.Column<int>(type: "integer", nullable: false),
                PretasPerda = table.Column<int>(type: "integer", nullable: false),
                PretasAcertos = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Analises", x => x.PartidaId);
                table.ForeignKey(
                    name: "FK_Analises_Partidas_PartidaId",
                    column: x => x.PartidaId,
                    principalTable: "Partidas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Denuncias",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PartidaId = table.Column<string>(type: "character varying(12)", nullable: false),
                AutorId = table.Column<string>(type: "text", nullable: false),
                AcusadoId = table.Column<string>(type: "text", nullable: false),
                Motivo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Detalhe = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CriadaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ResolvidaEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Denuncias", x => x.Id);
                table.ForeignKey(
                    name: "FK_Denuncias_AspNetUsers_AcusadoId",
                    column: x => x.AcusadoId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Denuncias_AspNetUsers_AutorId",
                    column: x => x.AutorId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Denuncias_Partidas_PartidaId",
                    column: x => x.PartidaId,
                    principalTable: "Partidas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Denuncias_AcusadoId",
            table: "Denuncias",
            column: "AcusadoId");

        migrationBuilder.CreateIndex(
            name: "IX_Denuncias_AutorId_PartidaId",
            table: "Denuncias",
            columns: new[] { "AutorId", "PartidaId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Denuncias_PartidaId",
            table: "Denuncias",
            column: "PartidaId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Analises");

        migrationBuilder.DropTable(
            name: "Denuncias");

        migrationBuilder.DropColumn(
            name: "ExcluidoEm",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Moderador",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "MotivoDaSuspensao",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "RevisadoEm",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "SuspensoEm",
            table: "AspNetUsers");
    }
}
