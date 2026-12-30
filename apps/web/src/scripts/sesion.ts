import type { UsuarioActual } from '@apunteunlu/shared';

/** Marca de esta pestaña: evita ocultar cada página mientras se vuelve a comprobar la sesión. La lee Layout.astro. */
const MARCA = 'con_sesion';

/** Accesos del menú que le tocaban la última vez, para mostrarlos sin esperar a la API. Lo lee Navegacion.astro. */
export const ACCESOS = 'accesos';

/** La API gratuita se duerme y tarda en arrancar: antes de darla por caída se le da este tiempo. */
const ESPERA = 45_000;

/** Marca de esta pestaña: el usuario dejó para después elegir sus carreras. */
export const CARRERAS_POSPUESTO = 'carreras_pospuesto';

function marcar(conSesion: boolean) {
	try {
		if (conSesion) sessionStorage.setItem(MARCA, '1');
		else {
			sessionStorage.removeItem(MARCA);
			sessionStorage.removeItem(ACCESOS);
		}
	} catch {
		// Si el navegador bloquea el almacenamiento, se espera la comprobación en cada página.
	}
}

const pedirSesion = () => fetch('/api/auth/me', { signal: AbortSignal.timeout(ESPERA) });

/** Cualquier otra respuesta es de una API caída o detenida (Azure contesta 403 cuando se agota la cuota). */
const esValida = ({ ok, status }: Response) => ok || status === 401;

export const apiResponde = () => pedirSesion().then(esValida, () => false);

/** Si falla enseguida, prueba una vez más: puede ser un corte de un momento. Si ya esperó todo, no insiste. */
async function pedirConReintento() {
	try {
		const respuesta = await pedirSesion();
		if (esValida(respuesta)) return respuesta;
	} catch (fallo) {
		if (fallo instanceof DOMException && fallo.name === 'TimeoutError') throw fallo;
	}
	await new Promise((seguir) => setTimeout(seguir, 3000));
	return pedirSesion();
}

async function consultar(): Promise<UsuarioActual | null> {
	const respuesta = await pedirConReintento();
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
