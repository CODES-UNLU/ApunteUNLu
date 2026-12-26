// Convierte Word y PowerPoint a PDF en el navegador, fuera de la página para no trabarla.
import { Ream } from 'reamkit';
import { quitarComentarios } from './comentarios';
import type { Conversion } from './material';

async function convertir(contenido: Uint8Array): Promise<Conversion> {
	const documento = Ream.parse(quitarComentarios(contenido));
	if (documento.format !== 'docx' && documento.format !== 'pptx') return {};
	const { bytes, losses } = await documento.convertWithReport('pdf');
	// Si no se pudo bajar una tipografía, los símbolos matemáticos salen como cuadrados vacíos: es peor que no convertir.
	return losses.some(({ severity, feature }) => severity === 'dropped' && feature === 'text') ? {} : { pdf: bytes };
}

self.addEventListener('message', async ({ data }: MessageEvent<[string, Uint8Array][]>) => {
	self.postMessage(await convertir(data[0][1]).catch((): Conversion => ({})));
});
