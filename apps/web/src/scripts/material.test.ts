import { expect, test } from 'bun:test';
import { agruparMaterial, compararNatural, sugerirTitulo } from './material';

const archivo = (nombre: string, type = 'application/pdf') => new File(['x'], nombre, { type });

test('sugiere el nombre del archivo, sin la extensión', () => {
	expect(sugerirTitulo([archivo('Resumen_unidad__3.v2.pdf')])).toBe('Resumen unidad 3.v2');
	expect(sugerirTitulo([archivo('Álgebra.pdf'.normalize('NFD'))])).toBe('Álgebra'.normalize('NFC'));
	expect(sugerirTitulo([archivo(`${'a'.repeat(200)}.pdf`)])).toHaveLength(120);
	expect(sugerirTitulo([archivo('grafico.png', 'image/png'), archivo('informe.tex', '')])).toBe('informe');
});

test('no sugiere nada con fotos', () => {
	expect(sugerirTitulo([archivo('IMG_2024.jpg', 'image/jpeg')])).toBe('');
	expect(sugerirTitulo([])).toBe('');
});

test('ordena números de forma natural', () => {
	expect(['Cap 10', 'Cap 2', 'Cap 1'].sort(compararNatural)).toEqual(['Cap 1', 'Cap 2', 'Cap 10']);
});

test('agrupa por carpeta respetando orden natural y mantiene los sueltos', () => {
	const items = [
		{ titulo: 'Programa', anio: 2025, carpeta: null },
		{ titulo: '[PT10] Final', anio: 2023, carpeta: 'Cap 10' },
		{ titulo: '[PT02-II] Piezas', anio: 2023, carpeta: 'Cap 2' },
		{ titulo: '[PT02-I] Conceptos', anio: 2023, carpeta: 'cap 2' },
		{ titulo: 'Parcial viejo', anio: 2022, carpeta: '1er parcial' },
		{ titulo: 'Parcial nuevo', anio: 2025, carpeta: '1er parcial' },
		{ titulo: 'Guía general', anio: 2024, carpeta: '   ' },
	];

	const { sueltos, carpetas } = agruparMaterial(items);

	expect(sueltos.map((x) => x.titulo)).toEqual(['Programa', 'Guía general']);
	expect(carpetas.map((c) => c.nombre)).toEqual(['1er parcial', 'Cap 2', 'Cap 10']);
	expect(carpetas[0].items.map((x) => x.titulo)).toEqual(['Parcial nuevo', 'Parcial viejo']);
	expect(carpetas[1].items.map((x) => x.titulo)).toEqual(['[PT02-I] Conceptos', '[PT02-II] Piezas']);
});
