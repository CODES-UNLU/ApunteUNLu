using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CentrosPorSedeYCarrera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "TodasLasSedes",
                table: "Centros",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CentrosCarreras",
                columns: table => new
                {
                    CentroId = table.Column<string>(type: "character varying(64)", nullable: false),
                    CarreraId = table.Column<string>(type: "character varying(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CentrosCarreras", x => new { x.CentroId, x.CarreraId });
                    table.ForeignKey(
                        name: "FK_CentrosCarreras_Carreras_CarreraId",
                        column: x => x.CarreraId,
                        principalTable: "Carreras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CentrosCarreras_Centros_CentroId",
                        column: x => x.CentroId,
                        principalTable: "Centros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CentrosCarreras_CarreraId",
                table: "CentrosCarreras",
                column: "CarreraId");

            // Pasa el centro único de cada carrera a la tabla nueva, antes de borrar la columna.
            migrationBuilder.Sql("""
                INSERT INTO "CentrosCarreras" ("CentroId", "CarreraId")
                SELECT "CentroId", "Id" FROM "Carreras" WHERE "CentroId" IS NOT NULL;
                """);

            // Los centros sin sedes elegidas, como el CODES, representan a toda la carrera.
            migrationBuilder.Sql("""
                UPDATE "Centros" SET "TodasLasSedes" = true
                WHERE "Id" NOT IN (SELECT "CentroId" FROM "CentrosSedes");
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Carreras_Centros_CentroId",
                table: "Carreras");

            migrationBuilder.DropIndex(
                name: "IX_Carreras_CentroId",
                table: "Carreras");

            migrationBuilder.DropColumn(
                name: "CentroId",
                table: "Carreras");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CentrosCarreras");

            migrationBuilder.DropColumn(
                name: "TodasLasSedes",
                table: "Centros");

            migrationBuilder.AddColumn<string>(
                name: "CentroId",
                table: "Carreras",
                type: "character varying(64)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Carreras_CentroId",
                table: "Carreras",
                column: "CentroId");

            migrationBuilder.AddForeignKey(
                name: "FK_Carreras_Centros_CentroId",
                table: "Carreras",
                column: "CentroId",
                principalTable: "Centros",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
