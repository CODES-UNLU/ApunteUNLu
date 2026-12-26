import Amphora from '@lucide/astro/icons/amphora';
import Atom from '@lucide/astro/icons/atom';
import Blocks from '@lucide/astro/icons/blocks';
import BookOpenText from '@lucide/astro/icons/book-open-text';
import BriefcaseBusiness from '@lucide/astro/icons/briefcase-business';
import Calculator from '@lucide/astro/icons/calculator';
import ChartScatter from '@lucide/astro/icons/chart-scatter';
import CodeXml from '@lucide/astro/icons/code-xml';
import CookingPot from '@lucide/astro/icons/cooking-pot';
import Dna from '@lucide/astro/icons/dna';
import Dumbbell from '@lucide/astro/icons/dumbbell';
import Factory from '@lucide/astro/icons/factory';
import FlaskConical from '@lucide/astro/icons/flask-conical';
import Globe from '@lucide/astro/icons/globe';
import Handshake from '@lucide/astro/icons/handshake';
import HeartPulse from '@lucide/astro/icons/heart-pulse';
import MapPinned from '@lucide/astro/icons/map-pinned';
import Microscope from '@lucide/astro/icons/microscope';
import Milk from '@lucide/astro/icons/milk';
import School from '@lucide/astro/icons/school';
import ScrollText from '@lucide/astro/icons/scroll-text';
import SearchCheck from '@lucide/astro/icons/search-check';
import Ship from '@lucide/astro/icons/ship';
import Sigma from '@lucide/astro/icons/sigma';
import Tractor from '@lucide/astro/icons/tractor';
import Trees from '@lucide/astro/icons/trees';
import University from '@lucide/astro/icons/university';
import Users from '@lucide/astro/icons/users';
import Volleyball from '@lucide/astro/icons/volleyball';
import { materias as materiasDeSistemas, type MateriaDePlan } from './materias';

export interface Carrera {
	/** Va en la dirección: /carreras/<id>. Sólo tienen página las carreras abiertas. */
	id: string;
	nombre: string;
	/** Nombre para lugares angostos, como la barra superior. */
	corto: string;
	/** Dibujo representativo, de Lucide (lucide.dev). No es un logo oficial. */
	icono: typeof Tractor;
	/** Centro de estudiantes que administra los apuntes. Sin centro, la carrera no está abierta. */
	centro?: string;
	materias?: MateriaDePlan[];
}

/**
 * Oferta de pregrado y grado, según unlu.edu.ar (consultado el 25/12/2026):
 * /carreras-pregrado-grado.html y /pregrado.html.
 *
 * El listado que administra el panel está en la base (tabla `Carreras`), y es el que define nombre, tipo y si se
 * muestra. Esto se usa para dibujar la página antes de consultar la API, y para el ícono, el centro y las materias.
 *
 * Para abrir una carrera, su centro de estudiantes tiene que aceptar participar.
 * Recién ahí se completan `centro` y `materias`.
 */
export const grupos: { titulo: string; carreras: Carrera[] }[] = [
	{
		titulo: 'Ingenierías',
		carreras: [
			{ id: 'agronomia', icono: Tractor, nombre: 'Ingeniería Agronómica', corto: 'Agronomía' },
			{ id: 'alimentos', icono: CookingPot, nombre: 'Ingeniería en Alimentos', corto: 'Alimentos' },
			{ id: 'industrial', icono: Factory, nombre: 'Ingeniería Industrial', corto: 'Industrial' },
		],
	},
	{
		titulo: 'Licenciaturas y Contador Público',
		carreras: [
			{
				id: 'administracion',
				icono: BriefcaseBusiness,
				nombre: 'Licenciatura en Administración',
				corto: 'Administración',
			},
			{ id: 'biologia', icono: Dna, nombre: 'Licenciatura en Ciencias Biológicas', corto: 'Biología' },
			{ id: 'educacion', icono: BookOpenText, nombre: 'Licenciatura en Ciencias de la Educación', corto: 'Educación' },
			{ id: 'comercio', icono: Ship, nombre: 'Licenciatura en Comercio Internacional', corto: 'Comercio' },
			{ id: 'contador', icono: Calculator, nombre: 'Contador Público', corto: 'Contador Público' },
			{
				id: 'educacion-fisica',
				icono: Dumbbell,
				nombre: 'Licenciatura en Educación Física',
				corto: 'Educación Física',
			},
			{
				id: 'educacion-inicial',
				icono: Blocks,
				nombre: 'Licenciatura en Educación Inicial',
				corto: 'Educación Inicial',
			},
			{ id: 'enfermeria', icono: HeartPulse, nombre: 'Licenciatura en Enfermería', corto: 'Enfermería' },
			{ id: 'geografia', icono: Globe, nombre: 'Licenciatura en Geografía', corto: 'Geografía' },
			{
				id: 'gestion-universitaria',
				icono: University,
				nombre: 'Licenciatura en Gestión Universitaria',
				corto: 'Gestión Universitaria',
			},
			{ id: 'historia', icono: Amphora, nombre: 'Licenciatura en Historia', corto: 'Historia' },
			{
				id: 'informacion-ambiental',
				icono: Trees,
				nombre: 'Licenciatura en Información Ambiental',
				corto: 'Información Ambiental',
			},
			{ id: 'matematica', icono: Sigma, nombre: 'Licenciatura en Matemática', corto: 'Matemática' },
			{
				id: 'sistemas',
				icono: CodeXml,
				nombre: 'Licenciatura en Sistemas de Información',
				corto: 'Sistemas',
				centro: 'CODES',
				materias: materiasDeSistemas,
			},
			{ id: 'trabajo-social', icono: Handshake, nombre: 'Licenciatura en Trabajo Social', corto: 'Trabajo Social' },
		],
	},
	{
		titulo: 'Profesorados',
		carreras: [
			{
				id: 'prof-biologia',
				icono: Microscope,
				nombre: 'Profesorado en Ciencias Biológicas',
				corto: 'Prof. en Biología',
			},
			{
				id: 'prof-educacion',
				icono: School,
				nombre: 'Profesorado en Ciencias de la Educación',
				corto: 'Prof. en Educación',
			},
			{
				id: 'prof-educacion-fisica',
				icono: Volleyball,
				nombre: 'Profesorado en Educación Física',
				corto: 'Prof. en Educación Física',
			},
			{
				id: 'prof-adultos',
				icono: Users,
				nombre: 'Profesorado en Enseñanza Media de Adultos',
				corto: 'Prof. de Adultos',
			},
			{ id: 'prof-fisica', icono: Atom, nombre: 'Profesorado en Física', corto: 'Prof. en Física' },
			{ id: 'prof-geografia', icono: MapPinned, nombre: 'Profesorado en Geografía', corto: 'Prof. en Geografía' },
			{ id: 'prof-historia', icono: ScrollText, nombre: 'Profesorado en Historia', corto: 'Prof. en Historia' },
			{
				id: 'prof-quimica',
				icono: FlaskConical,
				nombre: 'Profesorado Universitario en Química',
				corto: 'Prof. en Química',
			},
		],
	},
	{
		titulo: 'Pregrado',
		carreras: [
			{
				id: 'ciencia-de-datos',
				icono: ChartScatter,
				nombre: 'Analista Universitario en Ciencias de Datos',
				corto: 'Ciencias de Datos',
			},
			{
				id: 'industrias-lacteas',
				icono: Milk,
				nombre: 'Tecnicatura Universitaria en Industrias Lácteas',
				corto: 'Industrias Lácteas',
			},
			{
				id: 'inspeccion-de-alimentos',
				icono: SearchCheck,
				nombre: 'Tecnicatura Universitaria en Inspección de Alimentos',
				corto: 'Inspección de Alimentos',
			},
		],
	},
];

export const carrerasAbiertas = grupos
	.flatMap((grupo) => grupo.carreras)
	.filter((carrera) => carrera.centro);
