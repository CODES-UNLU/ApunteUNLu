const direccion = (nombre: string) => `/iconos/${encodeURIComponent(nombre)}.svg`;

/** Cambia el dibujo de un ícono ya puesto por otro de Lucide. Conserva su tamaño, color y grosor. */
export function ponerIcono(svg: SVGElement, nombre: string) {
	const dibujo = document.createElementNS('http://www.w3.org/2000/svg', 'use');
	dibujo.setAttribute('href', `${direccion(nombre)}#i`);
	svg.replaceChildren(dibujo);
}

/** De esos nombres, los que no existen en Lucide. Falla si no hay conexión. */
export async function iconosInexistentes(nombres: string[]) {
	const controlados = await Promise.all(
		[...new Set(nombres)].map(async (nombre) => {
			const { ok, status } = await fetch(direccion(nombre), { method: 'HEAD' });
			if (!ok && status !== 404) throw new Error(`No se pudo comprobar el ícono: ${status}`);
			return ok ? [] : [nombre];
		}),
	);
	return controlados.flat();
}
