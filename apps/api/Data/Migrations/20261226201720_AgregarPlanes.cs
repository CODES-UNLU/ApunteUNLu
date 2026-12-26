using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPlanes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlanesEstudio",
                columns: table => new
                {
                    CarreraId = table.Column<string>(type: "character varying(64)", nullable: false),
                    Numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Vigente = table.Column<bool>(type: "boolean", nullable: false),
                    PlanAnterior = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Fuente = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesEstudio", x => new { x.CarreraId, x.Numero });
                    table.ForeignKey(
                        name: "FK_PlanesEstudio_Carreras_CarreraId",
                        column: x => x.CarreraId,
                        principalTable: "Carreras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MateriasPlanes",
                columns: table => new
                {
                    CarreraId = table.Column<string>(type: "character varying(64)", nullable: false),
                    PlanNumero = table.Column<string>(type: "character varying(20)", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Anio = table.Column<int>(type: "integer", nullable: true),
                    Cuatrimestre = table.Column<int>(type: "integer", nullable: true),
                    HorasSemanales = table.Column<int>(type: "integer", nullable: true),
                    HorasTotales = table.Column<int>(type: "integer", nullable: true),
                    Correlativas = table.Column<string[]>(type: "text[]", nullable: false),
                    Requisito = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CodigoInterno = table.Column<bool>(type: "boolean", nullable: false),
                    Equivalencias = table.Column<string[]>(type: "text[]", nullable: false),
                    AclaracionEquivalencias = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MateriasPlanes", x => new { x.CarreraId, x.PlanNumero, x.Codigo });
                    table.ForeignKey(
                        name: "FK_MateriasPlanes_PlanesEstudio_CarreraId_PlanNumero",
                        columns: x => new { x.CarreraId, x.PlanNumero },
                        principalTable: "PlanesEstudio",
                        principalColumns: new[] { "CarreraId", "Numero" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlanesEstudio_CarreraId",
                table: "PlanesEstudio",
                column: "CarreraId",
                unique: true,
                filter: "\"Vigente\"");

            // Carga inicial de Sistemas, igual a docs/planes/. Se inserta una sola vez: después los planes se reemplazan
            // desde el panel, por eso no usa HasData.
            migrationBuilder.InsertData(
                table: "PlanesEstudio",
                columns: new[] { "CarreraId", "Numero", "Vigente", "PlanAnterior", "Fuente" },
                values: new object[,]
                {
                    { "sistemas", "17.14", true, "17.13", "https://www.unlu.edu.ar/carg-sistemas.html" },
                    { "sistemas", "17.13", false, null, "https://www.unlu.edu.ar/carg-sistemas-1713.html" },
                });

            migrationBuilder.InsertData(
                table: "MateriasPlanes",
                columns: new[] { "CarreraId", "PlanNumero", "Codigo", "Orden", "Nombre", "Anio", "Cuatrimestre", "HorasSemanales", "HorasTotales", "Correlativas", "Requisito", "CodigoInterno", "Equivalencias", "AclaracionEquivalencias" },
                values: new object[,]
                {
                    { "sistemas", "17.14", "19054", 0, "Competencias Básicas en Informática", null, null, null, null, new string[0], null, false, new string[] { "11074" }, null },
                    { "sistemas", "17.14", "39553", 1, "Competencias Básicas en Idioma Inglés", null, null, null, null, new string[0], null, false, new string[] { "31972" }, null },
                    { "sistemas", "17.14", "14026", 2, "Taller Introductorio de Interpretación de Problemas", null, null, 8, 48, new string[0], null, false, new string[] { "11072" }, null },
                    { "sistemas", "17.14", "11271", 3, "Introducción a la Programación", 1, 1, 6, 96, new string[0], null, false, new string[] { "11071" }, null },
                    { "sistemas", "17.14", "13014", 4, "Matemática Básica", 1, 1, 6, 96, new string[0], null, false, new string[] { "11072" }, null },
                    { "sistemas", "17.14", "21256", 5, "Introducción a los Sistemas de Información", 1, 1, 6, 96, new string[0], null, false, new string[] { "21056" }, null },
                    { "sistemas", "17.14", "11256", 6, "Sistemas de Información I", 1, 2, 6, 96, new string[] { "21256" }, null, false, new string[] { "11056" }, null },
                    { "sistemas", "17.14", "11274", 7, "Programación Estructurada", 1, 2, 6, 96, new string[] { "11271" }, null, false, new string[] { "11074" }, null },
                    { "sistemas", "17.14", "41407", 8, "Organización de Computadoras", 1, 2, 4, 64, new string[] { "13014" }, null, false, new string[0], null },
                    { "sistemas", "17.14", "13021", 9, "Álgebra Lineal y Geometría", 1, 2, 6, 96, new string[] { "13014" }, null, false, new string[] { "11072", "11073" }, null },
                    { "sistemas", "17.14", "11275", 10, "Estructuras de Datos y Algoritmos I", 2, 3, 4, 64, new string[] { "13014", "11274" }, null, false, new string[] { "11075" }, null },
                    { "sistemas", "17.14", "11258", 11, "Sistemas de Información II", 2, 3, 4, 64, new string[] { "11256" }, null, false, new string[] { "11058" }, null },
                    { "sistemas", "17.14", "13022", 12, "Análisis Matemático I", 2, 3, 8, 128, new string[] { "13014" }, null, false, new string[] { "11081" }, null },
                    { "sistemas", "17.14", "41426", 13, "Arquitectura de Computadoras", 2, 3, 6, 96, new string[] { "11271", "41407" }, null, false, new string[] { "41406" }, null },
                    { "sistemas", "17.14", "11276", 14, "Programación Orientada a Objetos", 2, 4, 4, 64, new string[] { "11275" }, null, false, new string[] { "11076" }, null },
                    { "sistemas", "17.14", "13923", 15, "Análisis Matemático II", 2, 4, 8, 128, new string[] { "13022" }, null, false, new string[] { "11082" }, null },
                    { "sistemas", "17.14", "11259", 16, "Sistemas de Información III", 2, 4, 4, 64, new string[] { "11258" }, null, false, new string[] { "11059" }, null },
                    { "sistemas", "17.14", "11410", 17, "Sistemas Operativos", 2, 4, 6, 96, new string[] { "41426", "11274" }, null, false, new string[0], null },
                    { "sistemas", "17.14", "11083", 18, "Estadística y Probabilidad", 3, 5, 6, 96, new string[] { "19054", "13022" }, null, false, new string[0], null },
                    { "sistemas", "17.14", "14027", 19, "Fundamentos de Redes de Datos", 3, 5, 4, 64, new string[] { "11410" }, null, false, new string[] { "10040" }, null },
                    { "sistemas", "17.14", "11286", 20, "Programación en Ambiente Web", 3, 5, 6, 96, new string[] { "11276", "11410" }, null, false, new string[] { "11086" }, null },
                    { "sistemas", "17.14", "11277", 21, "Bases de Datos Relacionales", 3, 5, 6, 96, new string[] { "11256", "11275", "11410" }, null, false, new string[] { "11077" }, null },
                    { "sistemas", "17.14", "21279", 22, "Gestión de Soluciones Innovadoras", 3, 6, 3, 48, new string[] { "11258" }, null, false, new string[0], "Vale Taller de Emprendimientos Tecnológicos (21420), que no figura entre las materias del plan 17.13." },
                    { "sistemas", "17.14", "11287", 23, "Seminario de Integración Profesional", 3, 6, 6, 96, new string[] { "11259", "11277", "11286" }, null, false, new string[] { "11087" }, null },
                    { "sistemas", "17.14", "11278", 24, "Bases de Datos Distribuidas", 3, 6, 6, 96, new string[] { "14027", "11277" }, null, false, new string[] { "11078" }, null },
                    { "sistemas", "17.14", "14028", 25, "Matemática Computacional", 3, 6, 4, 64, new string[] { "13923", "11083" }, null, false, new string[] { "11072", "11073" }, null },
                    { "sistemas", "17.14", "14029", 26, "Administración de Redes", 4, 7, 4, 64, new string[] { "14027", "14028" }, null, false, new string[0], "No figura en la tabla oficial de equivalencias. Por los temas, puede servirte el material de Administración y Gestión de Redes (11085), del plan 17.13." },
                    { "sistemas", "17.14", "14030", 27, "Estructuras de Datos y Algoritmos II", 4, 7, 4, 64, new string[] { "11275", "14028" }, null, false, new string[] { "11075" }, null },
                    { "sistemas", "17.14", "14031", 28, "Teoría de la Computación", 4, 7, 6, 96, new string[] { "14028", "11275" }, null, false, new string[] { "11412", "11417" }, null },
                    { "sistemas", "17.14", "11260", 29, "Sistemas de Información IV", 4, 7, 4, 64, new string[] { "11259" }, null, false, new string[] { "11060" }, null },
                    { "sistemas", "17.14", "11288", 30, "Gestión de Datos Masivos", 4, 8, 4, 64, new string[] { "11278", "14027", "11083" }, null, false, new string[] { "11088" }, null },
                    { "sistemas", "17.14", "14032", 31, "Diseño Avanzado de Software", 4, 8, 4, 64, new string[] { "14030", "11277" }, null, false, new string[0], null },
                    { "sistemas", "17.14", "41429", 32, "Sistemas Distribuidos y Programación Paralela", 4, 8, 6, 96, new string[] { "14029", "11286" }, null, false, new string[] { "41409" }, null },
                    { "sistemas", "17.14", "14034", 33, "Modelos de decisión y optimización", 4, 8, 4, 64, new string[] { "14028", "14030" }, null, false, new string[] { "41408" }, "También vale Modelos y Simulación (11408), que no figura entre las materias del plan 17.13." },
                    { "sistemas", "17.14", "11292", 34, "Seguridad Informática", 5, 9, 4, 64, new string[] { "14029", "11260" }, null, false, new string[] { "11092" }, null },
                    { "sistemas", "17.14", "11289", 35, "Inteligencia Artificial", 5, 9, 6, 96, new string[] { "13021", "11083", "14030" }, null, false, new string[] { "11089" }, "También vale Inteligencia Artificial (10043), que no figura entre las materias del plan 17.13." },
                    { "sistemas", "17.14", "14033", 36, "Bases de Datos Textuales", 5, 9, 4, 64, new string[] { "11288" }, null, false, new string[] { "11090" }, null },
                    { "sistemas", "17.14", "21258", 37, "Gestión de Proyectos", 5, 10, 4, 64, new string[] { "21279" }, null, false, new string[] { "21058" }, null },
                    { "sistemas", "17.14", "21257", 38, "Aspectos Profesionales y Sociales", 5, 10, 3, 48, new string[] { "21279" }, null, false, new string[] { "21057" }, null },
                    { "sistemas", "17.14", "11091", 39, "Taller de Tesina", 5, 10, 4, 64, new string[0], "IX cuatrimestre regular", false, new string[0], null },
                    { "sistemas", "17.14", "11293", 40, "Prácticas Socio-Técnico-Culturales", null, null, null, 80, new string[0], "VI cuatrimestre regular", false, new string[0], null },
                    { "sistemas", "17.14", "AO-1714", 41, "Actividades Optativas", null, null, null, 150, new string[0], "VI cuatrimestre regular y las correlativas específicas de cada actividad", true, new string[0], "Se pueden acreditar con otras materias de planes anteriores que no estén en la estructura del 17.14. Lo evalúa la Coordinación de la Carrera." },
                    { "sistemas", "17.14", "11294", 42, "Tesina de Grado", null, null, null, 120, new string[0], "Todas las actividades académicas", false, new string[0], null },
                    { "sistemas", "17.13", "11071", 0, "Introducción a la Programación", 1, 1, 6, 96, new string[0], null, false, new string[0], null },
                    { "sistemas", "17.13", "11072", 1, "Álgebra y Lógica Computacional", 1, 1, 6, 96, new string[0], null, false, new string[0], null },
                    { "sistemas", "17.13", "21056", 2, "Introducción a los Sistemas de Información", 1, 1, 6, 96, new string[0], null, false, new string[0], null },
                    { "sistemas", "17.13", "41407", 3, "Organización de Computadoras", 1, 1, 4, 64, new string[0], null, false, new string[0], null },
                    { "sistemas", "17.13", "11073", 4, "Matemática Discreta", 1, 2, 6, 96, new string[] { "11072" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11074", 5, "Programación I", 1, 2, 6, 96, new string[] { "11071" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "41406", 6, "Arquitectura de Computadoras", 1, 2, 6, 96, new string[] { "41407" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "31971", 7, "Inglés I", 1, 2, 4, 64, new string[0], null, false, new string[0], null },
                    { "sistemas", "17.13", "11081", 8, "Análisis Matemático I", 2, 3, 6, 96, new string[] { "11072" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11075", 9, "Programación II", 2, 3, 6, 96, new string[] { "11074" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11056", 10, "Sistemas de Información I", 2, 3, 6, 96, new string[] { "21056", "11074" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "31972", 11, "Inglés II", 2, 3, 4, 64, new string[] { "31971" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11082", 12, "Análisis Matemático II", 2, 4, 6, 96, new string[] { "11081" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11410", 13, "Sistemas Operativos", 2, 4, 6, 96, new string[] { "41406", "11075" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11076", 14, "Programación Orientada a Objetos", 2, 4, 4, 64, new string[] { "11075" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11077", 15, "Base de Datos I", 2, 4, 6, 96, new string[] { "11073", "11075", "11056" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11058", 16, "Sistemas de Información II", 3, 5, 4, 64, new string[] { "11056", "11076" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "10040", 17, "Teleinformática y Redes", 3, 5, 6, 96, new string[] { "11410" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11083", 18, "Estadística y Probabilidad", 3, 5, 6, 96, new string[] { "11081" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11079", 19, "Programación Funcional y Lógica", 3, 5, 4, 64, new string[] { "11073", "11074" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11059", 20, "Sistemas de Información III", 3, 6, 4, 64, new string[] { "11077", "11058" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11078", 21, "Base de Datos II", 3, 6, 6, 96, new string[] { "11077" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "21057", 22, "Aspectos Profesionales y Sociales", 3, 6, 4, 64, new string[] { "11056" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11085", 23, "Administración y Gestión de Redes", 3, 6, 6, 96, new string[] { "10040", "11083" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "41408", 24, "Modelos, Simulación y Teoría de la Decisión", 4, 7, 6, 96, new string[] { "11083" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "41409", 25, "Sistemas Distribuidos y Programación Paralela", 4, 7, 6, 96, new string[] { "11085" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11086", 26, "Programación en Ambiente Web", 4, 7, 6, 96, new string[] { "11058", "11085" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11087", 27, "Seminario de Integración Profesional", 4, 7, 6, 96, new string[] { "31972", "10040", "11059", "11078" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11412", 28, "Teoría de la Computación I", 4, 8, 6, 96, new string[] { "11075" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11088", 29, "Base de Datos Masivas (Gestión y Análisis)", 4, 8, 4, 64, new string[] { "11059", "11078", "41408" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "OP1", 30, "Optativa I", 4, 8, 4, 64, new string[0], "Todas las asignaturas del ciclo Analista Programador/a Universitario/a aprobadas", true, new string[0], null },
                    { "sistemas", "17.13", "11060", 31, "Sistemas de Información IV", 4, 8, 4, 64, new string[] { "11059", "11078" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11089", 32, "Sistemas Inteligentes", 5, 9, 6, 96, new string[] { "11412", "11079" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "OP2", 33, "Optativa II", 5, 9, 4, 64, new string[0], "Todas las asignaturas del ciclo Analista Programador/a Universitario/a aprobadas", true, new string[0], null },
                    { "sistemas", "17.13", "11092", 34, "Seguridad de la Información", 5, 9, 4, 64, new string[] { "11085", "21057" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11090", 35, "Recuperación de Información", 5, 9, 6, 96, new string[] { "11078", "11086" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11091", 36, "Taller de Tesina", 5, 9, 4, 64, new string[] { "11412", "11088", "11060" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11417", 37, "Teoría de la Computación II", 5, 10, 6, 96, new string[] { "11412" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "21058", 38, "Gestión de Proyectos", 5, 10, 4, 64, new string[] { "11060" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "OP3", 39, "Optativa III", 5, 10, 4, 64, new string[0], "Todas las asignaturas del ciclo Analista Programador/a Universitario/a aprobadas", true, new string[0], null },
                    { "sistemas", "17.13", "41410", 40, "Calidad de los Sistemas de Información", 5, 10, 4, 64, new string[] { "11060" }, null, false, new string[0], null },
                    { "sistemas", "17.13", "11095", 41, "Tesina de Grado", null, null, null, 200, new string[0], "Todas", false, new string[0], null },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MateriasPlanes");

            migrationBuilder.DropTable(
                name: "PlanesEstudio");
        }
    }
}
