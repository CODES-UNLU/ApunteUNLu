using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIconosMaterias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Icono",
                table: "MateriasPlanes",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            // Los de los planes de Sistemas que ya estaban cargados.
            migrationBuilder.Sql(
                """
                UPDATE "MateriasPlanes" AS m
                SET "Icono" = i.icono
                FROM (VALUES
                    ('19054', 'keyboard'),
                    ('39553', 'languages'),
                    ('31971', 'languages'),
                    ('31972', 'languages'),
                    ('14026', 'puzzle'),
                    ('11271', 'code'),
                    ('11071', 'code'),
                    ('13014', 'calculator'),
                    ('21256', 'building'),
                    ('21056', 'building'),
                    ('11256', 'clipboard-list'),
                    ('11056', 'clipboard-list'),
                    ('11258', 'workflow'),
                    ('11058', 'workflow'),
                    ('11259', 'layers'),
                    ('11059', 'layers'),
                    ('11260', 'blocks'),
                    ('11060', 'blocks'),
                    ('11274', 'braces'),
                    ('11074', 'braces'),
                    ('41407', 'circuit-board'),
                    ('13021', 'vector-square'),
                    ('11072', 'binary'),
                    ('11275', 'list-tree'),
                    ('11075', 'list-tree'),
                    ('13022', 'square-function'),
                    ('11081', 'square-function'),
                    ('13923', 'infinity'),
                    ('11082', 'infinity'),
                    ('41426', 'cpu'),
                    ('41406', 'cpu'),
                    ('11276', 'boxes'),
                    ('11076', 'boxes'),
                    ('11410', 'monitor-cog'),
                    ('11083', 'chart-spline'),
                    ('14027', 'network'),
                    ('10040', 'network'),
                    ('11286', 'globe'),
                    ('11086', 'globe'),
                    ('11277', 'database'),
                    ('11077', 'database'),
                    ('21279', 'lightbulb'),
                    ('11287', 'presentation'),
                    ('11087', 'presentation'),
                    ('11278', 'database-zap'),
                    ('11078', 'database-zap'),
                    ('14028', 'sigma'),
                    ('14029', 'router'),
                    ('11085', 'router'),
                    ('14030', 'git-fork'),
                    ('14031', 'regex'),
                    ('11412', 'regex'),
                    ('11417', 'repeat'),
                    ('11288', 'server'),
                    ('11088', 'server'),
                    ('14032', 'drafting-compass'),
                    ('41429', 'share-2'),
                    ('41409', 'share-2'),
                    ('14034', 'target'),
                    ('41408', 'target'),
                    ('11292', 'shield-check'),
                    ('11092', 'shield-check'),
                    ('11289', 'brain-circuit'),
                    ('11089', 'brain-circuit'),
                    ('14033', 'file-search'),
                    ('11090', 'file-search'),
                    ('21258', 'square-kanban'),
                    ('21058', 'square-kanban'),
                    ('21257', 'scale'),
                    ('21057', 'scale'),
                    ('11091', 'notebook-pen'),
                    ('11293', 'handshake'),
                    ('AO-1714', 'shapes'),
                    ('OP1', 'shapes'),
                    ('OP2', 'shapes'),
                    ('OP3', 'shapes'),
                    ('11294', 'graduation-cap'),
                    ('11095', 'graduation-cap'),
                    ('11073', 'waypoints'),
                    ('11079', 'lambda'),
                    ('41410', 'badge-check')
                ) AS i (codigo, icono)
                WHERE m."CarreraId" = 'sistemas' AND m."Codigo" = i.codigo;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Icono",
                table: "MateriasPlanes");
        }
    }
}
