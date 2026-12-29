import type { MateriaDePlan, Plan } from '@apunteunlu/shared';
import { expect, test } from 'bun:test';
import { origenMaterial } from './planes';

const materia = (codigo: string, nombre: string, extras: Partial<MateriaDePlan> = {}): MateriaDePlan => ({
	codigo,
	nombre,
	anio: 2,
	cuatrimestre: 3,
	horasSemanales: 4,
	horasTotales: 64,
	correlativas: [],
	requisito: null,
	codigoInterno: false,
	equivalencias: [],
	aclaracionEquivalencias: null,
	icono: null,
	...extras,
});

const planes: Plan[] = [
	{
		plan: '17.14',
		vigente: true,
		planAnterior: '17.13',
		fuente: null,
		materias: [
			materia('11258', 'Sistemas de Información II', { equivalencias: ['11058'] }),
			materia('11083', 'Estadística y Probabilidad'),
		],
	},
	{
		plan: '17.13',
		vigente: false,
		planAnterior: null,
		fuente: null,
		materias: [
			materia('11058', 'Sistemas de Información II'),
			materia('11083', 'Estadística y Probabilidad'),
			materia('OP1', 'Optativa I', { codigoInterno: true }),
		],
	},
];

test('no aclara origen si el material es de la misma materia', () => {
	expect(origenMaterial(planes, '11258', { materiaCodigo: '11258', planNumero: '17.14' })).toBe('');
});

test('muestra la materia y el plan de origen para una equivalencia', () => {
	expect(origenMaterial(planes, '11258', { materiaCodigo: '11058', planNumero: '17.13' })).toBe(
		'De Sistemas de Información II (11058), plan 17.13',
	);
	expect(origenMaterial(planes, '11058', { materiaCodigo: '11258', planNumero: '17.14' })).toBe(
		'De Sistemas de Información II (11258), plan 17.14',
	);
});

test('usa el plan del material cuando la materia equivalente existe en más de un plan', () => {
	expect(origenMaterial(planes, '15083', { materiaCodigo: '11083', planNumero: '17.13' })).toBe(
		'De Estadística y Probabilidad (11083), plan 17.13',
	);
	expect(origenMaterial(planes, '15083', { materiaCodigo: '11083', planNumero: '17.14' })).toBe(
		'De Estadística y Probabilidad (11083), plan 17.14',
	);
});

test('toma el plan encontrado si todavía no llega planNumero de la API', () => {
	expect(origenMaterial(planes, '11258', { materiaCodigo: '11058' })).toBe(
		'De Sistemas de Información II (11058), plan 17.13',
	);
});

test('omite el código en materias con código interno y devuelve vacío si no existe', () => {
	expect(origenMaterial(planes, 'AO-1714', { materiaCodigo: 'OP1', planNumero: '17.13' })).toBe(
		'De Optativa I, plan 17.13',
	);
	expect(origenMaterial(planes, '11258', { materiaCodigo: '99999', planNumero: '17.13' })).toBe('');
});
