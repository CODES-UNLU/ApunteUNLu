using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarMaterial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Materiales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CarreraId = table.Column<string>(type: "character varying(64)", nullable: false),
                    PlanNumero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MateriaCodigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    HashOriginal = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    HashArchivo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Paginas = table.Column<int>(type: "integer", nullable: false),
                    Tamano = table.Column<long>(type: "bigint", nullable: false),
                    SubidoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubidoEn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DecididoEn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AvisoVisto = table.Column<bool>(type: "boolean", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Titulo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Anio = table.Column<int>(type: "integer", nullable: true),
                    EnPendientes = table.Column<bool>(type: "boolean", nullable: false),
                    EnPublicados = table.Column<bool>(type: "boolean", nullable: false),
                    EnArchivo = table.Column<bool>(type: "boolean", nullable: false),
                    UltimaLectura = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Materiales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Materiales_AspNetUsers_SubidoPorId",
                        column: x => x.SubidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Materiales_Carreras_CarreraId",
                        column: x => x.CarreraId,
                        principalTable: "Carreras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DecisionesMateriales",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    Accion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DecisionesMateriales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DecisionesMateriales_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_DecisionesMateriales_Materiales_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "Materiales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PedidosArchivos",
                columns: table => new
                {
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidosArchivos", x => new { x.MaterialId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_PedidosArchivos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PedidosArchivos_Materiales_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "Materiales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DecisionesMateriales_MaterialId",
                table: "DecisionesMateriales",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_DecisionesMateriales_UsuarioId",
                table: "DecisionesMateriales",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Materiales_CarreraId_MateriaCodigo",
                table: "Materiales",
                columns: new[] { "CarreraId", "MateriaCodigo" });

            migrationBuilder.CreateIndex(
                name: "IX_Materiales_Estado",
                table: "Materiales",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Materiales_HashArchivo",
                table: "Materiales",
                column: "HashArchivo");

            migrationBuilder.CreateIndex(
                name: "IX_Materiales_HashOriginal",
                table: "Materiales",
                column: "HashOriginal",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Materiales_SubidoPorId",
                table: "Materiales",
                column: "SubidoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_PedidosArchivos_UsuarioId",
                table: "PedidosArchivos",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DecisionesMateriales");

            migrationBuilder.DropTable(
                name: "PedidosArchivos");

            migrationBuilder.DropTable(
                name: "Materiales");
        }
    }
}
