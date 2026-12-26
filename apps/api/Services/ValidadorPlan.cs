using System.Text.RegularExpressions;
using Api.DTOs;

namespace Api.Services;

/// <summary>
/// Controla el contenido de un plan antes de guardarlo. Las equivalencias las controla el controlador,
/// porque dependen de otro plan.
/// </summary>
public static partial class ValidadorPlan
{
    public const int LargoNumero = 20;
    public const int LargoCodigo = 20;
    public const int LargoNombre = 200;
    public const int LargoRequisito = 300;
    public const int LargoAclaracion = 500;
    public const int LargoFuente = 300;
    public const int LargoIcono = 60;
    private const int MaximoMaterias = 200;

    [GeneratedRegex(@"^[0-9A-Za-z]+([.-][0-9A-Za-z]+)*\z")]
    private static partial Regex Codigo();

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*\z")]
    private static partial Regex Icono();

    public static List<string> Validar(PlanDto plan)
    {
        var errores = new List<string>();

        if (!EsCodigo(plan.Plan, LargoNumero))
            errores.Add("Falta el número de plan o no es válido.");
        if (plan.Vigente is null)
            errores.Add("Falta indicar si el plan es el vigente.");
        if (plan.PlanAnterior is not null && !EsCodigo(plan.PlanAnterior, LargoNumero))
            errores.Add("El número del plan anterior no es válido.");
        if (plan.PlanAnterior is not null && plan.PlanAnterior == plan.Plan)
            errores.Add("Un plan no puede ser su propio plan anterior.");
        if (plan.Fuente is not null
            && (plan.Fuente.Length > LargoFuente
                || !Uri.TryCreate(plan.Fuente, UriKind.Absolute, out var fuente)
                || fuente.Scheme != Uri.UriSchemeHttps))
            errores.Add("La fuente tiene que ser una dirección https.");

        if (plan.Materias is not { Count: > 0 and <= MaximoMaterias })
        {
            errores.Add($"El plan tiene que tener entre 1 y {MaximoMaterias} materias.");
            return errores;
        }

        var codigos = new HashSet<string>();
        foreach (var (indice, materia) in plan.Materias.Index())
        {
            if (!EsCodigo(materia?.Codigo, LargoCodigo))
                errores.Add($"La materia número {indice + 1} no tiene código o no es válido.");
            else if (!codigos.Add(materia!.Codigo!))
                errores.Add($"El código {materia.Codigo} está repetido.");
        }

        foreach (var materia in plan.Materias)
        {
            if (materia?.Codigo is null)
                continue;

            if (string.IsNullOrWhiteSpace(materia.Nombre) || materia.Nombre.Length > LargoNombre)
                errores.Add($"{materia.Codigo}: falta el nombre o es demasiado largo.");
            if (materia.Anio is < 1 or > 10)
                errores.Add($"{materia.Codigo}: el año no es válido.");
            if (materia.Cuatrimestre is < 1 or > 20)
                errores.Add($"{materia.Codigo}: el cuatrimestre no es válido.");
            if (materia is { Cuatrimestre: not null, Anio: null })
                errores.Add($"{materia.Codigo}: tiene cuatrimestre pero no año.");
            if (materia.HorasSemanales is < 1 or > 100 || materia.HorasTotales is < 1 or > 5000)
                errores.Add($"{materia.Codigo}: las horas no son válidas. Si no tiene, van en null.");
            if (materia.Requisito?.Length > LargoRequisito)
                errores.Add($"{materia.Codigo}: el requisito es demasiado largo.");
            if (materia.AclaracionEquivalencias?.Length > LargoAclaracion)
                errores.Add($"{materia.Codigo}: la aclaración de las equivalencias es demasiado larga.");

            // Que exista en Lucide lo controla el panel, que tiene la biblioteca.
            if (materia.Icono is not null && (materia.Icono.Length > LargoIcono || !Icono().IsMatch(materia.Icono)))
                errores.Add($"{materia.Codigo}: el ícono no es válido. Va el nombre de Lucide, por ejemplo database.");

            foreach (var correlativa in materia.Correlativas ?? [])
            {
                if (correlativa is null || !codigos.Contains(correlativa))
                    errores.Add($"{materia.Codigo}: la correlativa {correlativa} no está en el plan.");
                else if (correlativa == materia.Codigo)
                    errores.Add($"{materia.Codigo}: no puede ser correlativa de sí misma.");
            }
        }

        return errores;
    }

    private static bool EsCodigo(string? texto, int largo) =>
        texto is not null && texto.Length <= largo && Codigo().IsMatch(texto);
}
