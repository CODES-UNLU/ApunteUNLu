import { materias as materiasDeSistemas, type MateriaDePlan } from './materias';

export interface Carrera {
	/** Va en la dirección: /carreras/<id>. */
	id: string;
	nombre: string;
	/** Nombre para lugares angostos, como la barra superior. */
	corto: string;
	/** Centro de estudiantes que administra los apuntes. Sin centro, la carrera no está abierta. */
	centro?: string;
	materias?: MateriaDePlan[];
}

/**
 * Oferta de pregrado y grado, según unlu.edu.ar (consultado el 25/12/2026):
 * /carreras-pregrado-grado.html y /pregrado.html.
 *
 * Para abrir una carrera, su centro de estudiantes tiene que aceptar participar.
 * Recién ahí se completan `centro` y `materias`.
 */
export const grupos: { titulo: string; fondo: string; carreras: Carrera[] }[] = [
	{
		titulo: 'Ingenierías',
		fondo: 'bg-anio-4',
		carreras: [
			{ id: 'agronomia', nombre: 'Ingeniería Agronómica', corto: 'Agronomía' },
			{ id: 'alimentos', nombre: 'Ingeniería en Alimentos', corto: 'Alimentos' },
			{ id: 'industrial', nombre: 'Ingeniería Industrial', corto: 'Industrial' },
		],
	},
	{
		titulo: 'Licenciaturas y Contador Público',
		fondo: 'bg-anio-2',
		carreras: [
			{ id: 'administracion', nombre: 'Licenciatura en Administración', corto: 'Administración' },
			{ id: 'biologia', nombre: 'Licenciatura en Ciencias Biológicas', corto: 'Biología' },
			{ id: 'educacion', nombre: 'Licenciatura en Ciencias de la Educación', corto: 'Educación' },
			{ id: 'comercio', nombre: 'Licenciatura en Comercio Internacional', corto: 'Comercio' },
			{ id: 'contador', nombre: 'Contador Público', corto: 'Contador Público' },
			{ id: 'educacion-fisica', nombre: 'Licenciatura en Educación Física', corto: 'Educación Física' },
			{ id: 'educacion-inicial', nombre: 'Licenciatura en Educación Inicial', corto: 'Educación Inicial' },
			{ id: 'enfermeria', nombre: 'Licenciatura en Enfermería', corto: 'Enfermería' },
			{ id: 'geografia', nombre: 'Licenciatura en Geografía', corto: 'Geografía' },
			{ id: 'gestion-universitaria', nombre: 'Licenciatura en Gestión Universitaria', corto: 'Gestión Universitaria' },
			{ id: 'historia', nombre: 'Licenciatura en Historia', corto: 'Historia' },
			{ id: 'informacion-ambiental', nombre: 'Licenciatura en Información Ambiental', corto: 'Información Ambiental' },
			{ id: 'matematica', nombre: 'Licenciatura en Matemática', corto: 'Matemática' },
			{
				id: 'sistemas',
				nombre: 'Licenciatura en Sistemas de Información',
				corto: 'Sistemas',
				centro: 'CODES',
				materias: materiasDeSistemas,
			},
			{ id: 'trabajo-social', nombre: 'Licenciatura en Trabajo Social', corto: 'Trabajo Social' },
		],
	},
	{
		titulo: 'Profesorados',
		fondo: 'bg-anio-3',
		carreras: [
			{ id: 'prof-biologia', nombre: 'Profesorado en Ciencias Biológicas', corto: 'Prof. en Biología' },
			{ id: 'prof-educacion', nombre: 'Profesorado en Ciencias de la Educación', corto: 'Prof. en Educación' },
			{ id: 'prof-educacion-fisica', nombre: 'Profesorado en Educación Física', corto: 'Prof. en Educación Física' },
			{ id: 'prof-adultos', nombre: 'Profesorado en Enseñanza Media de Adultos', corto: 'Prof. de Adultos' },
			{ id: 'prof-fisica', nombre: 'Profesorado en Física', corto: 'Prof. en Física' },
			{ id: 'prof-geografia', nombre: 'Profesorado en Geografía', corto: 'Prof. en Geografía' },
			{ id: 'prof-historia', nombre: 'Profesorado en Historia', corto: 'Prof. en Historia' },
			{ id: 'prof-quimica', nombre: 'Profesorado Universitario en Química', corto: 'Prof. en Química' },
		],
	},
	{
		titulo: 'Pregrado',
		fondo: 'bg-anio-5',
		carreras: [
			{ id: 'ciencia-de-datos', nombre: 'Analista Universitario en Ciencias de Datos', corto: 'Ciencias de Datos' },
			{ id: 'industrias-lacteas', nombre: 'Tecnicatura Universitaria en Industrias Lácteas', corto: 'Industrias Lácteas' },
			{
				id: 'inspeccion-de-alimentos',
				nombre: 'Tecnicatura Universitaria en Inspección de Alimentos',
				corto: 'Inspección de Alimentos',
			},
		],
	},
];

export const carreras = grupos.flatMap((grupo) => grupo.carreras);
export const carrerasAbiertas = carreras.filter((carrera) => carrera.centro);
