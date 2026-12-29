import type { CantidadesMaterial, MateriaDePlan, Plan } from '@apunteunlu/shared';
import { obtener } from './api';

/** Planes de una carrera, primero el vigente. */
export const obtenerPlanes = (carrera: string) =>
	obtener<Plan[]>(`/api/carreras/${encodeURIComponent(carrera)}/planes`);

/** Color de fondo de cada año. Las clases van completas para que Tailwind las encuentre. */
const fondos = ['bg-anio-1', 'bg-anio-2', 'bg-anio-3', 'bg-anio-4', 'bg-anio-5', 'bg-anio-6'];

export const fondoAnio = (anio: number | null) => fondos[Math.min(anio ?? fondos.length, fondos.length) - 1];

export const nombrePlan = ({ plan, vigente }: Plan) => (vigente ? `${plan} (vigente)` : plan);

/** Nombre con el código, salvo los códigos internos, que no se muestran. */
export const nombreMateria = ({ nombre, codigo, codigoInterno }: MateriaDePlan) =>
	codigoInterno ? nombre : `${nombre} (${codigo})`;

/**
 * De qué materia y plan viene un material cuando se muestra en una materia equivalente.
 * Vacío si es de la misma materia que se está viendo.
 */
export function origenMaterial(
	planes: Plan[],
	codigoActual: string,
	material: { materiaCodigo: string; planNumero?: string },
) {
	if (material.materiaCodigo === codigoActual) return '';
	const delPlan = planes.find(({ plan }) => plan === material.planNumero);
	const enSuPlan = delPlan?.materias.find(({ codigo }) => codigo === material.materiaCodigo);
	if (delPlan && enSuPlan) return `De ${nombreMateria(enSuPlan)}, plan ${delPlan.plan}`;

	const encontrada = planes.flatMap((plan) => {
		const materia = plan.materias.find(({ codigo }) => codigo === material.materiaCodigo);
		return materia ? [{ plan: plan.plan, materia }] : [];
	})[0];
	if (!encontrada) return '';
	return `De ${nombreMateria(encontrada.materia)}, plan ${material.planNumero || encontrada.plan}`;
}

export const momento = ({ anio, cuatrimestre }: MateriaDePlan) =>
	anio === null
		? 'Sin cuatrimestre fijo'
		: cuatrimestre === null
			? `${anio}.º año`
			: `${anio}.º año · ${cuatrimestre}.º cuatrimestre`;

/**
 * Cuánto material se ve en la página de una materia: el suyo y el de sus equivalentes, en los dos sentidos.
 * Sigue la misma regla que `GET /api/material`.
 */
export function contarMaterial(planes: Plan[], cantidades: CantidadesMaterial, codigo: string) {
	const codigos = new Set([codigo]);
	for (const materia of planes.flatMap(({ materias }) => materias)) {
		if (materia.codigo === codigo) for (const otro of materia.equivalencias) codigos.add(otro);
		else if (materia.equivalencias.includes(codigo)) codigos.add(materia.codigo);
	}
	return [...codigos].reduce((total, uno) => total + (cantidades[uno] ?? 0), 0);
}

/** La página es una sola por código: si la materia está en dos planes, comparte el material. */
export const direccionMateria = (carrera: string, codigo: string) =>
	`/carreras/${carrera}/materia?codigo=${encodeURIComponent(codigo)}`;
