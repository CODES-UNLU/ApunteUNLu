using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarInvitacionesCentros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InvitacionesCentros",
                columns: table => new
                {
                    CentroId = table.Column<string>(type: "character varying(64)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cargo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreadaEn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitacionesCentros", x => new { x.CentroId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_InvitacionesCentros_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvitacionesCentros_Centros_CentroId",
                        column: x => x.CentroId,
                        principalTable: "Centros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesCentros_CentroId_Cargo",
                table: "InvitacionesCentros",
                columns: new[] { "CentroId", "Cargo" },
                unique: true,
                filter: "\"Cargo\" <> 'miembro'");

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesCentros_UsuarioId",
                table: "InvitacionesCentros",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvitacionesCentros");
        }
    }
}
