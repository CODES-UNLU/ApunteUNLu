// Miniatura de la primera página, para los listados. La arma el navegador de quien revisa, a partir del PDF ya limpio.
// PDF.js se descarga recién cuando hace falta. Se usa la versión `legacy` porque anda en celulares más viejos.
import type { Resultado } from './api';
import { enviar } from './api';
import { direccionArchivo } from './material';

const ANCHO = 320;
/** Las hojas muy largas se cortan: en el listado se ve la parte de arriba. */
const ALTO_MAXIMO = 480;
const PLAZO = 30_000;

// Sin los .wasm, las hojas escaneadas (JBIG2 y JPEG 2000) salen en blanco. Las tipografías son para los PDF que no las traen.
const auxiliares = import.meta.glob<string>(
	[
		'../../node_modules/pdfjs-dist/wasm/{jbig2,openjpeg,qcms_bg}.wasm',
		'../../node_modules/pdfjs-dist/standard_fonts/*.{pfb,ttf}',
	],
	{ query: '?url', import: 'default' },
);

/** PDF.js pide estos archivos por su nombre, pero al compilar el sitio cambia. */
class ArchivosAuxiliares {
	async fetch({ filename }: { filename: string }) {
		const ruta = Object.keys(auxiliares).find((una) => una.endsWith(`/${filename}`));
		if (!ruta) throw new Error(`Falta ${filename}`);
		const respuesta = await fetch(await auxiliares[ruta]());
		if (!respuesta.ok) throw new Error(`No se pudo bajar ${filename}`);
		return new Uint8Array(await respuesta.arrayBuffer());
	}
}

async function dibujar(id: string, señal: AbortSignal): Promise<Blob> {
	const [pdfjs, { default: worker }, respuesta] = await Promise.all([
		import('pdfjs-dist/legacy/build/pdf.mjs'),
		import('pdfjs-dist/legacy/build/pdf.worker.min.mjs?url'),
		fetch(direccionArchivo(id), { signal: señal }),
	]);
	if (!respuesta.ok) throw new Error(`No se pudo leer el archivo: ${respuesta.status}`);
	pdfjs.GlobalWorkerOptions.workerSrc = worker;
	const carga = pdfjs.getDocument({
		data: new Uint8Array(await respuesta.arrayBuffer()),
		BinaryDataFactory: ArchivosAuxiliares,
		useWorkerFetch: false,
		disableWorkerRendering: true,
	});
	señal.addEventListener('abort', () => void carga.destroy());
	try {
		const pagina = await (await carga.promise).getPage(1);
		const vista = pagina.getViewport({ scale: ANCHO / pagina.getViewport({ scale: 1 }).width });
		const lienzo = document.createElement('canvas');
		lienzo.width = ANCHO;
		lienzo.height = Math.max(1, Math.min(ALTO_MAXIMO, Math.round(vista.height)));
		await pagina.render({ canvas: lienzo, viewport: vista, background: 'white' }).promise;
		// JPEG y no WebP, porque Safari no sabe crear WebP.
		const imagen = await new Promise<Blob | null>((listo) => lienzo.toBlob(listo, 'image/jpeg', 0.75));
		if (!imagen) throw new Error('No se pudo crear la imagen');
		return imagen;
	} finally {
		await carga.destroy();
	}
}

/** Devuelve `null` si no se pudo: la miniatura es un agregado y nunca frena la revisión. */
export async function crearMiniatura(id: string): Promise<Blob | null> {
	const corte = new AbortController();
	let reloj: ReturnType<typeof setTimeout>;
	const plazo = new Promise<never>((_, fallar) => {
		reloj = setTimeout(() => {
			corte.abort();
			fallar(new Error('Tardó demasiado'));
		}, PLAZO);
	});
	try {
		return await Promise.race([dibujar(id, corte.signal), plazo]);
	} catch (error) {
		console.warn('No se pudo crear la miniatura.', error);
		return null;
	} finally {
		clearTimeout(reloj!);
	}
}

export async function guardarMiniatura(id: string, imagen: Blob | null): Promise<Resultado<null>> {
	if (!imagen) return { error: 'No pudimos crear la vista previa. Probá de nuevo más tarde.' };
	const cuerpo = new FormData();
	cuerpo.append('imagen', imagen, 'miniatura.jpg');
	return enviar<null>('PUT', `/api/material/${id}/miniatura`, cuerpo);
}
