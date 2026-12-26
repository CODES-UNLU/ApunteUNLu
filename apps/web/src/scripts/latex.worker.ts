// Compila LaTeX a PDF en el navegador, con Tectonic (XeTeX). Se usa un motor nuevo para cada documento.
import { gunzip, TexEngine, untar } from 'glyphtex-engine';
import { unzipSync } from 'fflate';
import motor from 'glyphtex-engine/wasm?url';
import base from 'glyphtex-engine/bundle?url';
import algoritmos from 'glyphtex-engine/packs/pack-algorithms.tar.gz?url';
import beamer from 'glyphtex-engine/packs/pack-beamer-themes.tar.gz?url';
import cajas from 'glyphtex-engine/packs/pack-boxes.tar.gz?url';
import dibujo from 'glyphtex-engine/packs/pack-drafting.tar.gz?url';
import examenes from 'glyphtex-engine/packs/pack-exams.tar.gz?url';
import figuras from 'glyphtex-engine/packs/pack-figures.tar.gz?url';
import tipografias from 'glyphtex-engine/packs/pack-fonts-latinmodern.tar.gz?url';
import matematica from 'glyphtex-engine/packs/pack-math-helpers.tar.gz?url';
import referencias from 'glyphtex-engine/packs/pack-references.tar.gz?url';
import ciencias from 'glyphtex-engine/packs/pack-science.tar.gz?url';
import simbolos from 'glyphtex-engine/packs/pack-symbols.tar.gz?url';
import tablas from 'glyphtex-engine/packs/pack-tables-plus.tar.gz?url';
import escritura from 'glyphtex-engine/packs/pack-writing.tar.gz?url';
import iconos from 'glyphtex-engine/packs/pack-icons.tar.gz?url';
import revistas from 'glyphtex-engine/packs/pack-journal-classes.tar.gz?url';
import revistaMnras from 'glyphtex-engine/packs/pack-mnras.tar.gz?url';
import opentype from 'glyphtex-engine/packs/pack-opentype-fonts.tar.gz?url';
import correcciones from 'glyphtex-engine/packs/pack-review.tar.gz?url';
import plantillas from 'glyphtex-engine/packs/pack-template-helpers.tar.gz?url';
import espanol from '../tex/spanish.ldf?raw';
import babelEs from '../tex/babel-es.ini?raw';
import babelSpanish from '../tex/babel-spanish.tex?raw';
import babelUnd from '../tex/babel-und.ini?raw';
import type { Conversion } from './material';

const paquetes = [
	base, algoritmos, beamer, cajas, dibujo, examenes, figuras, tipografias, matematica, referencias, ciencias, simbolos,
	tablas, escritura, iconos, revistas, revistaMnras, opentype, correcciones, plantillas,
];
const MAXIMO_DESCOMPRIMIDO = 100 * 1024 * 1024;

/** El mensaje se le muestra a quien sube. */
class ErrorLatex extends Error {}

async function bajar(url: string) {
	const respuesta = await fetch(url);
	if (!respuesta.ok) throw new Error(`No se pudo bajar ${url}`);
	const datos = new Uint8Array(await respuesta.arrayBuffer());
	// Algunos servidores entregan los .gz ya descomprimidos.
	return untar(datos[0] === 0x1f && datos[1] === 0x8b ? await gunzip(datos) : datos);
}

/** Los documentos viejos pueden no estar en UTF-8, que es lo único que lee este motor. */
function leerTexto(datos: Uint8Array) {
	try {
		return new TextDecoder('utf-8', { fatal: true }).decode(datos);
	} catch {
		return new TextDecoder('windows-1252').decode(datos);
	}
}

/** Quita lo que este motor no necesita y lo hace fallar: ya usa Unicode y Latin Modern. */
const adaptar = (texto: string) =>
	texto
		.replace(/\\usepackage\s*\[[^\]]*\bT1\b[^\]]*\]\s*\{fontenc\}/g, '')
		.replace(/\\usepackage\s*(\[[^\]]*\])?\s*\{(lmodern|inputenc)\}/g, '');

function reunir(elegidos: [string, Uint8Array][]) {
	const archivos = new Map<string, Uint8Array>();
	let total = 0;
	for (const [nombre, datos] of elegidos) {
		if (!/\.zip$/i.test(nombre)) {
			archivos.set(nombre, datos);
			continue;
		}
		const contenido = unzipSync(datos, {
			filter: ({ name, originalSize }) => {
				total += originalSize;
				if (total > MAXIMO_DESCOMPRIMIDO) throw new ErrorLatex('El proyecto es demasiado grande.');
				// Los restos de otra compilación pueden hacer fallar esta.
				return !/(^|\/)(__MACOSX|\.)|\/$|\.(aux|toc|out|lof|lot|nav|snm|bbl|bcf|log|gz)$/i.test(name);
			},
		});
		for (const [ruta, uno] of Object.entries(contenido)) archivos.set(ruta, uno);
	}
	return archivos;
}

async function compilar(elegidos: [string, Uint8Array][]): Promise<Conversion> {
	const archivos = reunir(elegidos);
	const textos = new Map<string, string>();
	for (const [ruta, datos] of archivos)
		if (/\.(tex|sty|cls|bib|def|tikz)$/i.test(ruta)) textos.set(ruta, adaptar(leerTexto(datos)));

	const principales = [...textos.keys()]
		.filter((ruta) => /\.tex$/i.test(ruta) && /^[^%\n]*\\documentclass/m.test(textos.get(ruta)!))
		.sort((a, b) => a.split('/').length - b.split('/').length || Number(/main\.tex$/i.test(b)) - Number(/main\.tex$/i.test(a)));
	const [principal] = principales;
	if (!principal) throw new ErrorLatex('No encontramos el documento principal: tiene que haber un .tex con \\documentclass.');

	const instancia = await TexEngine.load(fetch(motor));
	for (const paquete of await Promise.all(paquetes.map(bajar))) instancia.addFiles(paquete);
	instancia.addFiles({
		'spanish.ldf': espanol,
		'babel-es.ini': babelEs,
		'babel-spanish.tex': babelSpanish,
		'babel-und.ini': babelUnd,
	});

	// Las rutas del documento son relativas a la carpeta del archivo principal.
	const carpeta = principal.slice(0, principal.lastIndexOf('/') + 1);
	for (const [ruta, datos] of archivos)
		instancia.addFile(ruta.startsWith(carpeta) ? ruta.slice(carpeta.length) : ruta, textos.get(ruta) ?? datos);

	const hoy = new Date();
	const resultado = instancia.compile({
		entry: principal.slice(carpeta.length),
		jobname: 'documento',
		paper: 'a4',
		// Para \today, y para que el mismo proyecto dé el mismo PDF durante el día.
		deterministic: true,
		buildDate: Date.UTC(hoy.getFullYear(), hoy.getMonth(), hoy.getDate(), 12) / 1000,
	});
	const pdf = resultado.status === 'failed' ? undefined : instancia.pdf('documento');
	const error = resultado.diagnostics.find(({ severity }) => severity === 'error');
	const detalle = error && `${error.line ? `Línea ${error.line}: ` : ''}${error.message}`;
	if (!pdf) throw new ErrorLatex(`El documento no compiló. ${detalle ?? ''}`.trim());
	return {
		pdf,
		aviso:
			resultado.status === 'errors'
				? `Compiló con errores, así que puede faltar algo. ${detalle ?? ''}`.trim()
				: resultado.diagnostics.some(({ message }) => /missing character/i.test(message))
					? 'Hay caracteres que no se pudieron mostrar.'
					: undefined,
	};
}

self.addEventListener('message', async ({ data }: MessageEvent<[string, Uint8Array][]>) => {
	let respuesta: Conversion;
	try {
		respuesta = await compilar(data);
	} catch (error) {
		respuesta = { error: error instanceof ErrorLatex ? error.message : undefined };
	}
	self.postMessage(respuesta);
});
