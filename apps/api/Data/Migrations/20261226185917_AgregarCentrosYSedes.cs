using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCentrosYSedes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CentroId",
                table: "Carreras",
                type: "character varying(64)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Centros",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Centros", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sedes",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Direccion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sedes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MiembrosCentros",
                columns: table => new
                {
                    CentroId = table.Column<string>(type: "character varying(64)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cargo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MiembrosCentros", x => new { x.CentroId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_MiembrosCentros_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MiembrosCentros_Centros_CentroId",
                        column: x => x.CentroId,
                        principalTable: "Centros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CentrosSedes",
                columns: table => new
                {
                    CentroId = table.Column<string>(type: "character varying(64)", nullable: false),
                    SedeId = table.Column<string>(type: "character varying(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CentrosSedes", x => new { x.CentroId, x.SedeId });
                    table.ForeignKey(
                        name: "FK_CentrosSedes_Centros_CentroId",
                        column: x => x.CentroId,
                        principalTable: "Centros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CentrosSedes_Sedes_SedeId",
                        column: x => x.SedeId,
                        principalTable: "Sedes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Carreras_CentroId",
                table: "Carreras",
                column: "CentroId");

            migrationBuilder.CreateIndex(
                name: "IX_CentrosSedes_SedeId",
                table: "CentrosSedes",
                column: "SedeId");

            migrationBuilder.CreateIndex(
                name: "IX_MiembrosCentros_CentroId_Cargo",
                table: "MiembrosCentros",
                columns: new[] { "CentroId", "Cargo" },
                unique: true,
                filter: "\"Cargo\" <> 'miembro'");

            migrationBuilder.CreateIndex(
                name: "IX_MiembrosCentros_UsuarioId",
                table: "MiembrosCentros",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Carreras_Centros_CentroId",
                table: "Carreras",
                column: "CentroId",
                principalTable: "Centros",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Carga inicial, una sola vez: después se administran desde el panel (ver AgregarCarreras).
            // Sedes según unlu.edu.ar/sedes-centros.html (consultado el 26/12/2026).
            migrationBuilder.InsertData(
                table: "Sedes",
                columns: new[] { "Id", "Nombre", "Direccion", "Activa" },
                values: new object[,]
                {
                    { "central", "Sede Central", "Cruce de las rutas nacionales 5 y 7, Luján (CP 6700)", true },
                    { "san-miguel", "Centro Regional San Miguel", "Av. Ricardo Balbín 1617, San Miguel (CP 1663)", true },
                    { "chivilcoy", "Centro Regional Chivilcoy", "El Grito de Alcorta 110, Chivilcoy (CP 6620)", true },
                    { "campana", "Centro Regional Campana", "Vicente López y Bertolini, Campana (CP 2804)", true },
                    { "san-fernando", "Delegación San Fernando", "Av. del Libertador 1700, San Fernando (CP 1646)", true },
                    { "capital-federal", "Capital Federal", "Ecuador 871, Capital Federal (CP 1214)", true },
                    { "mercedes", "Mercedes", "Instituto Saturnino Unzué, calles 26 y 47, Mercedes (CP 6600)", true },
                });

            // Sistemas ya estaba abierta, a cargo del CODES. Sus sedes y su conducción se cargan desde el panel.
            migrationBuilder.InsertData(
                table: "Centros",
                columns: new[] { "Id", "Nombre", "Activo" },
                values: new object[] { "codes", "CODES", true });

            migrationBuilder.UpdateData(
                table: "Carreras",
                keyColumn: "Id",
                keyValue: "sistemas",
                column: "CentroId",
                value: "codes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Carreras_Centros_CentroId",
                table: "Carreras");

            migrationBuilder.DropTable(
                name: "CentrosSedes");

            migrationBuilder.DropTable(
                name: "MiembrosCentros");

            migrationBuilder.DropTable(
                name: "Sedes");

            migrationBuilder.DropTable(
                name: "Centros");

            migrationBuilder.DropIndex(
                name: "IX_Carreras_CentroId",
                table: "Carreras");

            migrationBuilder.DropColumn(
                name: "CentroId",
                table: "Carreras");
        }
    }
}
