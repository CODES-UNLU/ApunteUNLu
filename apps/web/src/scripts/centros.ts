import type { CentroACargo } from '@apunteunlu/shared';

const lista = new Intl.ListFormat('es');

/** «CODES» si es de toda la carrera, o «Centro X (Sede Central, Campana)» si es de algunas sedes. */
export const describirCentros = (centros: CentroACargo[]) =>
	lista.format(
		centros.map(({ nombre, todasLasSedes, sedes }) =>
			todasLasSedes || sedes.length === 0 ? nombre : `${nombre} (${sedes.join(', ')})`,
		),
	);
