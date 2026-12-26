import type { UsuarioActual } from '@apunteunlu/shared';

/** Marca de esta pestaña: evita ocultar cada página mientras se vuelve a comprobar la sesión. La lee Layout.astro. */
const MARCA = 'con_sesion';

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

/** Centros donde el usuario es presidencia o vicepresidencia. Sólo decide qué mostrar. */
export const centrosQueConduce = (usuario: UsuarioActual | null) =>
	usuario?.centros.filter((centro) => centro.cargo !== 'miembro') ?? [];

/** Sólo decide qué mostrar: los permisos los controla la API. */
export const esAdministrador = (usuario: UsuarioActual | null) => !!usuario?.roles.includes('administrador');
