using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCarreras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Carreras",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Corto = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Carreras", x => x.Id);
                });

            // Carga inicial: se inserta una sola vez. Después las mantiene un administrador desde el panel,
            // por eso no usa HasData, que pisaría sus cambios en migraciones futuras.
            migrationBuilder.InsertData(
                table: "Carreras",
                columns: new[] { "Id", "Nombre", "Corto", "Tipo", "Activa" },
                values: new object[,]
                {
                    { "agronomia", "Ingeniería Agronómica", "Agronomía", "Ingenierías", true },
                    { "alimentos", "Ingeniería en Alimentos", "Alimentos", "Ingenierías", true },
                    { "industrial", "Ingeniería Industrial", "Industrial", "Ingenierías", true },
                    { "administracion", "Licenciatura en Administración", "Administración", "Licenciaturas y Contador Público", true },
                    { "biologia", "Licenciatura en Ciencias Biológicas", "Biología", "Licenciaturas y Contador Público", true },
                    { "educacion", "Licenciatura en Ciencias de la Educación", "Educación", "Licenciaturas y Contador Público", true },
                    { "comercio", "Licenciatura en Comercio Internacional", "Comercio", "Licenciaturas y Contador Público", true },
                    { "contador", "Contador Público", "Contador Público", "Licenciaturas y Contador Público", true },
                    { "educacion-fisica", "Licenciatura en Educación Física", "Educación Física", "Licenciaturas y Contador Público", true },
                    { "educacion-inicial", "Licenciatura en Educación Inicial", "Educación Inicial", "Licenciaturas y Contador Público", true },
                    { "enfermeria", "Licenciatura en Enfermería", "Enfermería", "Licenciaturas y Contador Público", true },
                    { "geografia", "Licenciatura en Geografía", "Geografía", "Licenciaturas y Contador Público", true },
                    { "gestion-universitaria", "Licenciatura en Gestión Universitaria", "Gestión Universitaria", "Licenciaturas y Contador Público", true },
                    { "historia", "Licenciatura en Historia", "Historia", "Licenciaturas y Contador Público", true },
                    { "informacion-ambiental", "Licenciatura en Información Ambiental", "Información Ambiental", "Licenciaturas y Contador Público", true },
                    { "matematica", "Licenciatura en Matemática", "Matemática", "Licenciaturas y Contador Público", true },
                    { "sistemas", "Licenciatura en Sistemas de Información", "Sistemas", "Licenciaturas y Contador Público", true },
                    { "trabajo-social", "Licenciatura en Trabajo Social", "Trabajo Social", "Licenciaturas y Contador Público", true },
                    { "prof-biologia", "Profesorado en Ciencias Biológicas", "Prof. en Biología", "Profesorados", true },
                    { "prof-educacion", "Profesorado en Ciencias de la Educación", "Prof. en Educación", "Profesorados", true },
                    { "prof-educacion-fisica", "Profesorado en Educación Física", "Prof. en Educación Física", "Profesorados", true },
                    { "prof-adultos", "Profesorado en Enseñanza Media de Adultos", "Prof. de Adultos", "Profesorados", true },
                    { "prof-fisica", "Profesorado en Física", "Prof. en Física", "Profesorados", true },
                    { "prof-geografia", "Profesorado en Geografía", "Prof. en Geografía", "Profesorados", true },
                    { "prof-historia", "Profesorado en Historia", "Prof. en Historia", "Profesorados", true },
                    { "prof-quimica", "Profesorado Universitario en Química", "Prof. en Química", "Profesorados", true },
                    { "ciencia-de-datos", "Analista Universitario en Ciencias de Datos", "Ciencias de Datos", "Pregrado", true },
                    { "industrias-lacteas", "Tecnicatura Universitaria en Industrias Lácteas", "Industrias Lácteas", "Pregrado", true },
                    { "inspeccion-de-alimentos", "Tecnicatura Universitaria en Inspección de Alimentos", "Inspección de Alimentos", "Pregrado", true },
                });

            migrationBuilder.CreateTable(
                name: "CarrerasCursadas",
                columns: table => new
                {
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    CarreraId = table.Column<string>(type: "character varying(64)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CarrerasCursadas", x => new { x.UsuarioId, x.CarreraId });
                    table.ForeignKey(
                        name: "FK_CarrerasCursadas_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CarrerasCursadas_Carreras_CarreraId",
                        column: x => x.CarreraId,
                        principalTable: "Carreras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CarrerasCursadas_CarreraId",
                table: "CarrerasCursadas",
                column: "CarreraId");

            migrationBuilder.AddForeignKey(
                name: "FK_AdministradoresCarreras_Carreras_CarreraId",
                table: "AdministradoresCarreras",
                column: "CarreraId",
                principalTable: "Carreras",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdministradoresCarreras_Carreras_CarreraId",
                table: "AdministradoresCarreras");

            migrationBuilder.DropTable(
                name: "CarrerasCursadas");

            migrationBuilder.DropTable(
                name: "Carreras");
        }
    }
}
