import type { Aporte, Plan } from '../packages/shared/src/index.ts';
import { expect, test } from 'bun:test';
import { mkdirSync, mkdtempSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import type { Item, Lote } from './subir-apuntes';
import { agrupar, armarTabla, buscarAlertas, calcularCodigo, encontrarNuevo, ubicar, validar } from './subir-apuntes';

const planes = [{ plan: '17.14', materias: [{ codigo: '14001', nombre: 'Materia | uno' }] }] as Plan[];
const item = (cambios: Partial<Item> = {}): Item => ({
	archivos: ['a.pdf'],
	paginas: 3,
	alertas: [],
	plan: '17.14',
	materia: '14001',
	tipo: 'apuntes',
	titulo: 'Resumen',
	anio: null,
	carpeta: null,
	revisadas: 3,
	decision: 'aprobar',
	nota: null,
	...cambios,
});
const lote = (...items: Item[]): Lote => ({ carreraId: 'sistemas', items });

test('cada PDF es un material y las fotos de una carpeta van juntas y en orden', () => {
	expect(agrupar(['p/10.jpg', 'b.pdf', 'p/2.jpg', 'q/1.PNG', 'nota.docx'])).toEqual([['b.pdf'], ['p/2.jpg', 'p/10.jpg'], ['q/1.PNG']]);
});

test('avisa de posibles datos personales y dice en qué página', () => {
	const alertas = buscarAlertas('Unidad 1\nNota: ver anexo\f Legajo 123456\nalguien@ejemplo.com\nDNI: 1\n12.345.678\nTema 2');
	expect(alertas.map((una) => una.slice(0, 7))).toEqual(['pág. 1:', 'pág. 2:', 'pág. 2:', 'pág. 2:', 'pág. 2:']);
	expect(buscarAlertas('Los estudiantes resuelven la guía\f')).toEqual([]);
});

test('no se aprueba lo que no se miró entero', () => {
	expect(validar(lote(item()), planes)).toEqual([]);
	expect(validar(lote(item({ revisadas: 2 })), planes)[0]).toContain('2 de 3');
	expect(validar(lote(item({ paginas: null, revisadas: 0 })), planes)).toHaveLength(1);
});

test('controla la materia, la decisión y los archivos repetidos', () => {
	expect(validar(lote(item({ materia: '99999' })), planes)[0]).toContain('no está en el plan');
	expect(validar(lote(item({ decision: null })), planes)[0]).toContain('falta decidir');
	expect(validar(lote(item({ decision: 'dudoso' })), planes)[0]).toContain('motivo');
	expect(validar(lote(item(), item()), planes)[0]).toContain('más de un material');
	// Lo dudoso puede ir sin tipo ni título: lo completa quien revisa.
	expect(validar(lote(item({ decision: 'dudoso', nota: 'Tiene un nombre', titulo: null, tipo: null, revisadas: 1 })), planes)).toEqual([]);
	expect(validar(lote(item({ decision: 'omitir', nota: 'No es un apunte', materia: null, plan: null })), planes)).toEqual([]);
});

test('el código cambia con el lote, los archivos o el sitio, pero no con el resultado', () => {
	const codigo = (uno: Lote, hash = 'h', sitio = 's') => calcularCodigo(sitio, uno, () => hash);
	const original = codigo(lote(item()));
	expect(codigo(lote(item({ resultado: { estado: 'publicado', id: '1' } })))).toBe(original);
	expect(codigo(lote(item({ titulo: 'Otro' })))).not.toBe(original);
	expect(codigo(lote(item()), 'otro')).not.toBe(original);
	expect(codigo(lote(item()), 'h', 'otro')).not.toBe(original);
});

test('la tabla muestra las alertas de lo que se publica', () => {
	const tabla = armarTabla(lote(item({ alertas: ['pág. 1: Legajo 1'] }), item({ archivos: ['b.pdf'], decision: 'dudoso', nota: 'Firma' })), planes);
	expect(tabla).toContain('Materia \\| uno (17.14)');
	expect(tabla).toContain('#1, pág. 1: Legajo 1');
	expect(tabla).toContain('#2 b.pdf');
});

test('solo reconoce lo subido si no hay dudas', () => {
	const aporte = (id: string, titulo: string | null = 'T') => ({ id, titulo, estado: 'pendiente' }) as Aporte;
	expect(encontrarNuevo(new Set(['1']), [aporte('2'), aporte('1')], 'T')).toBe('2');
	expect(encontrarNuevo(new Set(), [aporte('2'), aporte('1')], 'T')).toBeNull();
	expect(encontrarNuevo(new Set(), [aporte('2', 'Otro')], 'T')).toBeNull();
});

test('no deja salir de la carpeta', () => {
	const base = mkdtempSync(join(tmpdir(), 'apuntes-prueba-'));
	try {
		mkdirSync(join(base, 'dentro'));
		writeFileSync(join(base, 'secreto.pdf'), '');
		writeFileSync(join(base, 'dentro', 'a.pdf'), '');
		symlinkSync(join(base, 'secreto.pdf'), join(base, 'dentro', 'enlace.pdf'));
		expect(ubicar(join(base, 'dentro'), 'a.pdf')).toEndWith('a.pdf');
		expect(() => ubicar(join(base, 'dentro'), '../secreto.pdf')).toThrow('fuera');
		expect(() => ubicar(join(base, 'dentro'), 'enlace.pdf')).toThrow('fuera');
	} finally {
		rmSync(base, { recursive: true });
	}
});
