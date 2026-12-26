import type { MateriaDePlan, Plan } from '@apunteunlu/shared';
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

export const momento = ({ anio, cuatrimestre }: MateriaDePlan) =>
	anio === null
		? 'Sin cuatrimestre fijo'
		: cuatrimestre === null
			? `${anio}.º año`
			: `${anio}.º año · ${cuatrimestre}.º cuatrimestre`;

/** La página es una sola por código: si la materia está en dos planes, comparte el material. */
export const direccionMateria = (carrera: string, codigo: string) =>
	`/carreras/${carrera}/materia?codigo=${encodeURIComponent(codigo)}`;
