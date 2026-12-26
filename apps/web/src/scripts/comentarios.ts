import { strFromU8, strToU8, unzipSync, zipSync } from 'fflate';

/** El conversor escribe los comentarios al final, con el nombre de quien los hizo: se quitan antes. */
export function quitarComentarios(contenido: Uint8Array) {
	const partes = unzipSync(contenido);
	for (const ruta of Object.keys(partes)) {
		if (/(^|\/)(comments|commentAuthors|authors|people)[^/]*(\/|\.xml$)/i.test(ruta)) delete partes[ruta];
		else if (/^word\/[^/]+\.xml$/.test(ruta))
			partes[ruta] = strToU8(
				strFromU8(partes[ruta]).replace(/<w:comment(Reference|RangeStart|RangeEnd)\b[^>]*?(\/>|>\s*<\/w:comment\1>)/g, ''),
			);
	}
	return zipSync(partes, { level: 0, mtime: '2000-01-01' });
}
