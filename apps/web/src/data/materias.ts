// Materias de la Licenciatura en Sistemas.
import sistemas from './sistemas.json';

export interface MateriaDePlan {
	codigo: string;
	nombre: string;
	anio: number;
	cuatrimestre: number;
	plan: string;
	/** Los códigos internos (por ejemplo, TES-1714) no se muestran. */
	mostrarCodigo: boolean;
}

export const PLAN_VIGENTE = '17.14';

// Primero el plan vigente, que es el que cursa la mayoría.
const planes = sistemas
	.map((plan) => plan.plan_numero)
	.sort((a, b) => Number(b === PLAN_VIGENTE) - Number(a === PLAN_VIGENTE));

/** Una entrada por materia y plan: una materia que está en los dos planes aparece dos veces. */
export const materias: MateriaDePlan[] = planes.flatMap((numero) =>
	sistemas
		.filter((plan) => plan.plan_numero === numero)
		.flatMap((plan) =>
			plan.materias.map((materia) => ({
				codigo: materia.codigo,
				nombre: materia.nombre,
				anio: Number(materia.anio),
				cuatrimestre: Number(materia.cuatrimestre),
				plan: numero,
				mostrarCodigo: !('mostrarCodigo' in materia && materia.mostrarCodigo === false) && !/^OP\d$/.test(materia.codigo),
			})),
		),
);

/** Color de fondo de cada año. Las clases van completas para que Tailwind las encuentre. */
export const fondoAnio: Record<number, string> = {
	1: 'bg-anio-1',
	2: 'bg-anio-2',
	3: 'bg-anio-3',
	4: 'bg-anio-4',
	5: 'bg-anio-5',
	6: 'bg-anio-6',
};
