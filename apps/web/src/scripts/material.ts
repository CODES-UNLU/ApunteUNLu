const numero = new Intl.NumberFormat('es-AR', { maximumFractionDigits: 1 });

export const direccionArchivo = (id: string) => `/api/material/${id}/archivo`;

/** «12 páginas · 3,4 MB» */
export const describirArchivo = ({ paginas, tamano }: { paginas: number; tamano: number }) =>
	`${paginas} ${paginas === 1 ? 'página' : 'páginas'} · ${tamano < 1e6 ? `${Math.ceil(tamano / 1e3)} KB` : `${numero.format(tamano / 1e6)} MB`}`;

/** Igual que `MaterialDto.LargoTitulo` en la API. */
const LARGO_TITULO = 120;

/** Título para sugerir según los archivos elegidos. Vacío si son fotos: la cámara les pone nombres que no dicen nada. */
export function sugerirTitulo(archivos: File[]) {
	const archivo = archivos.find(esLatex) ?? archivos[0];
	if (!archivo || archivo.type.startsWith('image/')) return '';
	return archivo.name
		.normalize('NFC')
		.replace(/\.[^.]+$/, '')
		.replace(/[_\s]+/g, ' ')
		.trim()
		.slice(0, LARGO_TITULO)
		.trim();
}

const LADO_MAXIMO = 2200;

/**
 * Achica una foto antes de subirla, para gastar menos datos del celular. De paso se pierden sus datos ocultos,
 * aunque el que los garantiza es el servidor. Si el navegador no puede, se sube como está.
 */
export async function achicarFoto(foto: File): Promise<Blob> {
	try {
		const imagen = await createImageBitmap(foto);
		const escala = Math.min(1, LADO_MAXIMO / Math.max(imagen.width, imagen.height));
		const lienzo = document.createElement('canvas');
		lienzo.width = Math.round(imagen.width * escala);
		lienzo.height = Math.round(imagen.height * escala);
		const contexto = lienzo.getContext('2d')!;
		contexto.fillStyle = 'white';
		contexto.fillRect(0, 0, lienzo.width, lienzo.height);
		contexto.drawImage(imagen, 0, 0, lienzo.width, lienzo.height);
		imagen.close();
		const chica = await new Promise<Blob | null>((listo) => lienzo.toBlob(listo, 'image/jpeg', 0.85));
		return chica && chica.size < foto.size ? chica : foto;
	} catch {
		return foto;
	}
}

export const esDeOffice = ({ name }: File) => /\.(docx|pptx)$/i.test(name);

/** Los formatos anteriores a 2007 pierden tablas y numeraciones al convertirlos. */
export const esDeOfficeViejo = ({ name }: File) => /\.(doc|ppt)$/i.test(name);

/** Un .tex, con sus imágenes o no, o el .zip del proyecto, como lo descarga Overleaf. */
export const esLatex = ({ name }: File) => /\.(tex|zip)$/i.test(name);

/** Resultado de los conversores. Sin `pdf`, no se pudo; `error` es el motivo, si se lo puede explicar. */
export interface Conversion {
	pdf?: Uint8Array;
	aviso?: string;
	error?: string;
}

const PLAZO_CONVERSION = 180_000;

/** Convierte a PDF sin que los archivos salgan del navegador. Cada conversor se descarga recién cuando hace falta. */
export async function convertirAPdf(archivos: File[]): Promise<Conversion> {
	const contenido = await Promise.all(
		archivos.map(async (archivo) => [archivo.name, new Uint8Array(await archivo.arrayBuffer())] as const),
	);
	const conversor = archivos.some(esLatex)
		? new Worker(new URL('./latex.worker.ts', import.meta.url), { type: 'module' })
		: new Worker(new URL('./conversor.worker.ts', import.meta.url), { type: 'module' });
	try {
		return await new Promise<Conversion>((listo) => {
			setTimeout(() => listo({ error: 'Tardó demasiado.' }), PLAZO_CONVERSION);
			conversor.addEventListener('error', () => listo({}));
			conversor.addEventListener('message', ({ data }: MessageEvent<Conversion>) => listo(data));
			conversor.postMessage(contenido);
		});
	} finally {
		conversor.terminate();
	}
}
