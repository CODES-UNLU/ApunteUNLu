import { expect, test } from 'bun:test';
import { sugerirTitulo } from './material';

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
