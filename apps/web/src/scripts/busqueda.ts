/** Sin tildes ni mayúsculas, para que "algebra" encuentre "Álgebra". */
const normalizar = (texto: string) =>
	texto
		.normalize('NFD')
		.replace(/\p{Diacritic}/gu, '')
		.toLowerCase()
		.trim();

/** Indica si el texto contiene todas las palabras buscadas, en cualquier orden. */
export function coincide(texto: string, busqueda: string) {
	const contenido = normalizar(texto);
	return normalizar(busqueda)
		.split(/\s+/)
		.every((palabra) => contenido.includes(palabra));
}
