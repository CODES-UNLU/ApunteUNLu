import type { UsuarioActual } from '@apunteunlu/shared';

/** Marca de esta pestaña: evita ocultar cada página mientras se vuelve a comprobar la sesión. La lee Layout.astro. */
const MARCA = 'con_sesion';

/** Marca de esta pestaña: el usuario dejó para después elegir sus carreras. */
export const CARRERAS_POSPUESTO = 'carreras_pospuesto';

function marcar(conSesion: boolean) {
	try {
		if (conSesion) sessionStorage.setItem(MARCA, '1');
		else sessionStorage.removeItem(MARCA);
	} catch {
		// Si el navegador bloquea el almacenamiento, se espera la comprobación en cada página.
	}
}

async function consultar(): Promise<UsuarioActual | null> {
	const respuesta = await fetch('/api/auth/me');
	if (respuesta.status === 401) {
		marcar(false);
		return null;
	}
	if (!respuesta.ok) throw new Error(`La API respondió ${respuesta.status}`);
	marcar(true);
	return respuesta.json();
}

let consulta: Promise<UsuarioActual | null> | undefined;

/** Usuario con sesión abierta, o `null`. Consulta una sola vez por página y falla si la API no responde. */
export const obtenerUsuario = () => (consulta ??= consultar());

/** Cierra la sesión y recarga la página, que lleva a /ingresar si la requiere. Falla si la API no responde bien. */
export async function cerrarSesion() {
	const respuesta = await fetch('/api/auth/logout', { method: 'POST' });
	if (!respuesta.ok) throw new Error(`La API respondió ${respuesta.status}`);
	marcar(false);
	try {
		sessionStorage.removeItem(CARRERAS_POSPUESTO);
	} catch {
		// Si el navegador bloquea el almacenamiento, no hay nada que borrar.
	}
	location.reload();
}

/** Centros donde el usuario es presidencia o vicepresidencia. Sólo decide qué mostrar. */
export const centrosQueConduce = (usuario: UsuarioActual | null) =>
	usuario?.centros.filter((centro) => centro.cargo !== 'miembro') ?? [];

/** Puede revisar el material de alguna carrera. Sólo decide qué mostrar. */
export const puedeRevisar = (usuario: UsuarioActual | null) =>
	esAdministrador(usuario) || (usuario?.carrerasAdministradas.length ?? 0) > 0;

/** Sólo decide qué mostrar: los permisos los controla la API. */
export const esAdministrador = (usuario: UsuarioActual | null) => !!usuario?.roles.includes('administrador');
