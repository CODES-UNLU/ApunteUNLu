// Sube y aprueba una carpeta de apuntes con la sesión de quien lo ejecuta. Lo usa la skill `subir-apuntes`: el agente lee
// los archivos y completa el lote; acá está todo lo que se puede controlar sin leerlos. Ver docs/subida-de-material.md.
import type { Aporte, CarreraListada, MaterialPublicado, Plan, TipoMaterial, UsuarioActual } from '../packages/shared/src/index.ts';
import { createHash } from 'node:crypto';
import { chmodSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, realpathSync, renameSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { homedir, tmpdir } from 'node:os';
import { basename, dirname, join, relative, resolve, sep } from 'node:path';

const SITIO = new URL(process.env.APUNTES_URL ?? 'https://apuntes.codesunlu.com.ar').origin;
const ES_LOCAL = ['localhost', '127.0.0.1'].includes(new URL(SITIO).hostname);
const CONFIGURACION = process.env.APUNTES_CONFIG ?? join(homedir(), '.config', 'apuntes');
const ARCHIVO_SESION = join(CONFIGURACION, 'sesion');
const ARCHIVO_CONSUMO = join(CONFIGURACION, 'consumo.json');
const COOKIE = 'apuntes.sesion';
const NOMBRE_LOTE = 'apuntes-lote.json';

const MB = 1024 * 1024;
// Iguales a los de la API (MaterialController y MaterialDto).
const MAXIMO_ENVIO = 25 * MB;
const MAXIMO_FOTOS = 40;
const LARGO_TITULO = 120;
const LARGO_CARPETA = 80;
const TIPOS: readonly TipoMaterial[] = ['apuntes', 'parciales', 'finales'];
/** De los 165 MB de salida por día del plan gratuito de la API, para dejarle lugar al sitio y a lo que se mueve a Drive. */
export const TOPE_DIARIO = 100 * MB;

const ES_FOTO = /\.(jpe?g|png|webp)$/i;
const ES_PDF = /\.pdf$/i;
const SIN_CONVERTIR = /\.(docx?|pptx?|odt|odp|tex|zip|heic|heif)$/i;

export type Decision = 'aprobar' | 'dudoso' | 'omitir';

export interface Resultado {
	/** Falta si nunca se llegó a subir. */
	id?: string;
	estado: 'subido' | 'publicado' | 'para revisar' | 'repetido' | 'error';
	detalle?: string;
	/** Si no se pudo crear, se vuelve a probar la próxima vez. */
	miniatura?: boolean;
}

export interface Item {
	/** Un PDF, o las fotos de un mismo material en orden. Rutas dentro de la carpeta. */
	archivos: string[];
	paginas: number | null;
	/** Líneas que podrían tener datos personales, según el texto del PDF. Que no haya no significa nada. */
	alertas: string[];
	plan: string | null;
	materia: string | null;
	tipo: TipoMaterial | null;
	titulo: string | null;
	anio: number | null;
	carpeta: string | null;
	/** Cuántas páginas se miraron. Para aprobar tienen que ser todas. */
	revisadas: number;
	decision: Decision | null;
	/** Por qué es dudoso o se omite. */
	nota: string | null;
	resultado?: Resultado;
}

export interface Lote {
	carreraId: string;
	items: Item[];
}

/** Error para mostrar tal cual, sin el detalle técnico. */
class Aviso extends Error {}

// ---- Controles que no dependen de la red ----

const natural = new Intl.Collator('es', { numeric: true, sensitivity: 'base' });

/** Cada PDF es un material. Las fotos de una misma carpeta se proponen como uno solo, en orden. */
export function agrupar(rutas: string[]): string[][] {
	const fotos = new Map<string, string[]>();
	const grupos: string[][] = [];
	for (const ruta of rutas.toSorted(natural.compare)) {
		if (ES_PDF.test(ruta)) grupos.push([ruta]);
		else if (ES_FOTO.test(ruta)) {
			const grupo = fotos.get(dirname(ruta));
			if (grupo) grupo.push(ruta);
			else {
				const nuevo = [ruta];
				fotos.set(dirname(ruta), nuevo);
				grupos.push(nuevo);
			}
		}
	}
	return grupos;
}

const SOSPECHAS = [
	/\b(legajo|d\.?n\.?i\.?|documento|alumn[oa]s?|estudiantes?|apellidos?|nombre y|integrantes?|autor(es|a|as)?|nota|calificaci[oó]n)\b\s*(n[°ºro.]*)?\s*:/i,
	/\blegajo\b.*\d{3,}/i,
	/[\w.+-]+@[\w-]+\.\w+/,
	/\b\d{1,2}\.\d{3}\.\d{3}\b/,
];

/** Ayuda a no pasar nada por alto, pero no ve lo que está en una imagen. `texto` separa las páginas con \f, como pdftotext. */
export function buscarAlertas(texto: string): string[] {
	const alertas = texto.split('\f').flatMap((pagina, indice) =>
		pagina
			.split('\n')
			.map((linea) => linea.trim().replace(/\s+/g, ' '))
			.filter((linea) => SOSPECHAS.some((sospecha) => sospecha.test(linea)))
			.map((linea) => `pág. ${indice + 1}: ${linea.slice(0, 100)}`),
	);
	return alertas.length > 8 ? [...alertas.slice(0, 8), `y ${alertas.length - 8} más`] : alertas;
}

/** Qué falta corregir en el lote antes de poder mostrarlo. */
export function validar(lote: Lote, planes: Plan[]): string[] {
	const errores: string[] = [];
	const usados = new Set<string>();
	const actual = new Date().getFullYear();
	lote.items.forEach((item, indice) => {
		const error = (texto: string) => errores.push(`#${indice + 1} (${item.archivos[0] ?? 'sin archivos'}): ${texto}`);
		if (item.archivos.length === 0) error('no tiene archivos.');
		for (const archivo of item.archivos) {
			if (usados.has(archivo)) error(`${archivo} está en más de un material.`);
			usados.add(archivo);
		}
		if (item.archivos.some((uno) => ES_PDF.test(uno)) && item.archivos.length > 1) error('un PDF va solo, sin otros archivos.');
		if (!item.archivos.every((uno) => ES_PDF.test(uno) || ES_FOTO.test(uno))) error('solo se aceptan PDF y fotos.');
		if (item.archivos.length > MAXIMO_FOTOS) error(`tiene más de ${MAXIMO_FOTOS} fotos.`);
		if (!item.decision || !['aprobar', 'dudoso', 'omitir'].includes(item.decision)) return error('falta decidir: aprobar, dudoso u omitir.');
		if (item.decision !== 'aprobar' && !item.nota?.trim()) error('falta el motivo en «nota».');
		if (item.decision === 'omitir') return;

		const plan = planes.find((uno) => uno.plan === item.plan);
		if (!plan) error(`el plan ${item.plan} no existe.`);
		else if (!plan.materias.some(({ codigo }) => codigo === item.materia)) error(`la materia ${item.materia} no está en el plan ${item.plan}.`);
		if ((item.titulo?.trim().length ?? 0) > LARGO_TITULO) error(`el título pasa los ${LARGO_TITULO} caracteres.`);
		if (item.decision === 'dudoso') return;

		if (!item.titulo?.trim()) error('falta el título.');
		if (!item.tipo || !TIPOS.includes(item.tipo)) error(`el tipo tiene que ser ${TIPOS.join(', ')}.`);
		if (item.anio !== null && !(Number.isInteger(item.anio) && item.anio >= 1973 && item.anio <= actual)) error('revisá el año.');
		if ((item.carpeta?.trim().length ?? 0) > LARGO_CARPETA) error(`la carpeta pasa los ${LARGO_CARPETA} caracteres.`);
		if (item.paginas === null) error('no se pudieron contar las páginas: no se puede aprobar.');
		else if (item.revisadas !== item.paginas) error(`se miraron ${item.revisadas} de ${item.paginas} páginas: para aprobar hay que mirarlas todas.`);
	});
	return errores;
}

/**
 * Identifica exactamente lo que se mostró: si después cambia el lote o un archivo, el OK deja de servir.
 * No cuenta el resultado, para poder seguir un lote cortado con el mismo OK.
 */
export function calcularCodigo(sitio: string, lote: Lote, hashDe: (archivo: string) => string): string {
	const contenido = lote.items.map(({ resultado: _, ...item }) => [item, item.decision === 'omitir' ? [] : item.archivos.map(hashDe)]);
	return createHash('sha256').update(JSON.stringify([sitio, lote.carreraId, contenido])).digest('hex').slice(0, 8);
}

/** Lo que gasta de la salida de la API: una copia a Azure y, si se aprueba, otra a R2. */
export const calcularGasto = (bytes: number, decision: Decision) => (decision === 'aprobar' ? 2 : 1) * bytes;

export function armarTabla(lote: Lote, planes: Plan[]): string {
	const celda = (texto: unknown) => String(texto ?? '—').replace(/\s+/g, ' ').replaceAll('|', '\\|');
	const numerados = lote.items.map((item, indice) => ({ ...item, numero: indice + 1 }));
	const nombrar = ({ archivos }: Item) => (archivos.length === 1 ? archivos[0] : `${archivos[0]} y ${archivos.length - 1} más`);
	const materia = (item: Item) => {
		const encontrada = planes.find(({ plan }) => plan === item.plan)?.materias.find(({ codigo }) => codigo === item.materia);
		return encontrada ? `${encontrada.nombre} (${item.plan})` : null;
	};
	const partes: string[] = [];
	const aprobar = numerados.filter(({ decision }) => decision === 'aprobar');
	if (aprobar.length > 0) {
		partes.push(
			`### Se publican (${aprobar.length})\n`,
			'| # | Archivo | Materia | Tipo | Título | Año | Carpeta | Págs. |\n| --: | :-- | :-- | :-- | :-- | :-- | :-- | --: |',
			...aprobar.map((uno) =>
				`| ${[uno.numero, nombrar(uno), materia(uno), uno.tipo, uno.titulo, uno.anio, uno.carpeta, uno.paginas].map(celda).join(' | ')} |`),
		);
		const conAlertas = aprobar.filter(({ alertas }) => alertas.length > 0);
		if (conAlertas.length > 0)
			partes.push('\n**Se publican, pero su texto tiene líneas para mirar:**\n', ...conAlertas.flatMap(({ numero, alertas }) => alertas.map((una) => `- #${numero}, ${celda(una)}`)));
	}
	const listar = (titulo: string, decision: Decision) => {
		const elegidos = numerados.filter((uno) => uno.decision === decision);
		if (elegidos.length > 0)
			partes.push(`\n### ${titulo} (${elegidos.length})\n`, ...elegidos.map((uno) => `- #${uno.numero} ${celda(nombrar(uno))}${materia(uno) ? ` · ${celda(materia(uno))}` : ''}: ${celda(uno.nota)}`));
	};
	listar('Se suben sin aprobar, para mirarlos en /revision', 'dudoso');
	listar('No se suben', 'omitir');
	return partes.join('\n');
}

/** El material recién subido: la API no devuelve su identificador. Tiene que haber uno solo posible. */
export function encontrarNuevo(antes: ReadonlySet<string>, ahora: Aporte[], titulo: string | null): string | null {
	const nuevos = ahora.filter((uno) => !antes.has(uno.id) && uno.estado === 'pendiente' && (uno.titulo ?? null) === titulo);
	return nuevos.length === 1 ? nuevos[0].id : null;
}

// ---- Archivos locales ----

const leerJson = <T>(ruta: string): T => JSON.parse(readFileSync(ruta, 'utf8'));

/** De a uno y sin dejarlo a medias, porque de esto depende poder seguir si se corta. */
function guardarJson(ruta: string, datos: unknown) {
	writeFileSync(`${ruta}.tmp`, `${JSON.stringify(datos, null, '\t')}\n`);
	renameSync(`${ruta}.tmp`, ruta);
}

function recorrer(carpeta: string, desde = carpeta): string[] {
	return readdirSync(desde, { withFileTypes: true }).flatMap((entrada) => {
		if (entrada.name.startsWith('.')) return [];
		const ruta = join(desde, entrada.name);
		if (entrada.isDirectory()) return recorrer(carpeta, ruta);
		return entrada.isFile() ? [relative(carpeta, ruta)] : [];
	});
}

/** No deja salir de la carpeta: lo que dice un apunte no puede hacer que se suba otra cosa. */
export function ubicar(carpeta: string, archivo: string): string {
	const base = realpathSync(carpeta);
	const ruta = resolve(base, archivo);
	if (!existsSync(ruta)) throw new Aviso(`No está ${archivo}.`);
	if (!realpathSync(ruta).startsWith(base + sep)) throw new Aviso(`${archivo} está fuera de la carpeta.`);
	return ruta;
}

function abrirLote(carpeta: string): Lote {
	const ruta = join(carpeta, NOMBRE_LOTE);
	if (!existsSync(ruta)) throw new Aviso(`Falta ${ruta}. Primero corré «preparar».`);
	try {
		return leerJson<Lote>(ruta);
	} catch {
		throw new Aviso(`${ruta} no es un JSON válido.`);
	}
}

function ejecutar(comando: string[]): Uint8Array | null {
	try {
		const { success, stdout } = Bun.spawnSync(comando, { stdout: 'pipe', stderr: 'ignore' });
		return success ? stdout : null;
	} catch {
		return null; // No está instalado.
	}
}

const aTexto = (datos: Uint8Array | null) => (datos ? new TextDecoder().decode(datos) : '');
const hashDe = (carpeta: string) => (archivo: string) =>
	createHash('sha256').update(readFileSync(ubicar(carpeta, archivo))).digest('hex');
const pesar = (carpeta: string, item: Item) => item.archivos.reduce((total, uno) => total + statSync(ubicar(carpeta, uno)).size, 0);

/** El plan gratuito cuenta la salida por día, en UTC. */
const hoy = () => new Date().toISOString().slice(0, 10);

function leerConsumo(): number {
	if (!existsSync(ARCHIVO_CONSUMO)) return 0;
	const { dia, bytes } = leerJson<{ dia: string; bytes: number }>(ARCHIVO_CONSUMO);
	return dia === hoy() ? bytes : 0;
}

// ---- API ----

function leerSesion(): string {
	if (!existsSync(ARCHIVO_SESION)) throw new Aviso('Falta la sesión. Corré «bun scripts/subir-apuntes.ts sesion» en tu terminal.');
	chmodSync(ARCHIVO_SESION, 0o600);
	return readFileSync(ARCHIVO_SESION, 'utf8').trim();
}

interface Respuesta {
	estado: number;
	datos: any;
	/** Mensaje de la API, en español. */
	error?: string;
}

async function pedir(metodo: string, ruta: string, cuerpo?: FormData | object): Promise<Respuesta> {
	const conArchivos = cuerpo instanceof FormData;
	const respuesta = await fetch(`${SITIO}${ruta}`, {
		method: metodo,
		headers: {
			Cookie: `${COOKIE}=${leerSesion()}`,
			...(cuerpo && !conArchivos ? { 'Content-Type': 'application/json' } : {}),
		},
		body: conArchivos ? cuerpo : cuerpo && JSON.stringify(cuerpo),
		// La sesión no se manda a otro sitio.
		redirect: 'manual',
		// La API puede estar dormida, y limpiar un archivo grande tarda.
		signal: AbortSignal.timeout(180_000),
	});
	const texto = await respuesta.text();
	let datos: any = null;
	try {
		datos = texto ? JSON.parse(texto) : null;
	} catch {
		// Una página de error de Azure o de Cloudflare.
	}
	if (respuesta.status === 401) throw new Aviso('La sesión venció o no sirve. Corré «bun scripts/subir-apuntes.ts sesion» en tu terminal.');
	if (respuesta.ok) return { estado: respuesta.status, datos };
	return { estado: respuesta.status, datos, error: datos?.detail ?? `La API respondió ${respuesta.status}.` };
}

async function obtener<T>(ruta: string): Promise<T> {
	const { datos, error } = await pedir('GET', ruta);
	if (error !== undefined) throw new Aviso(`${ruta}: ${error}`);
	return datos;
}

const obtenerPlanes = (carreraId: string) => obtener<Plan[]>(`/api/carreras/${encodeURIComponent(carreraId)}/planes`);

async function elegirCarrera(pedida?: string): Promise<CarreraListada> {
	const [usuario, todas] = await Promise.all([obtener<UsuarioActual>('/api/auth/me'), obtener<CarreraListada[]>('/api/carreras')]);
	const posibles = todas.filter(({ id, centros, planes }) =>
		centros.length > 0 && planes.length > 0
		&& (usuario.roles.includes('administrador') || usuario.carrerasAdministradas.includes(id)));
	if (posibles.length === 0) throw new Aviso('Tu cuenta no puede revisar el material de ninguna carrera abierta.');
	const elegida = pedida ? posibles.find(({ id }) => id === pedida) : posibles.length === 1 ? posibles[0] : undefined;
	if (!elegida) throw new Aviso(`Elegí una carrera con --carrera: ${posibles.map(({ id }) => id).join(', ')}.`);
	return elegida;
}

/** Lee el PDF ya limpio. Recién aprobado puede fallar, porque la API lo está pasando de un almacenamiento al otro. */
async function bajar(id: string): Promise<Uint8Array | null> {
	for (const espera of [0, 1000, 3000, 8000]) {
		await Bun.sleep(espera);
		const primera = await fetch(`${SITIO}/api/material/${id}/archivo`, {
			// Como cuando lo lee el sitio, para que no cuente como visita.
			headers: { Cookie: `${COOKIE}=${leerSesion()}`, 'Sec-Fetch-Dest': 'empty' },
			redirect: 'manual',
			signal: AbortSignal.timeout(60_000),
		});
		// El enlace lleva a R2 o a Azure: va sin la sesión.
		const enlace = primera.headers.get('location');
		const respuesta = enlace ? await fetch(enlace, { signal: AbortSignal.timeout(60_000) }) : primera;
		if (respuesta.ok) return new Uint8Array(await respuesta.arrayBuffer());
		if (respuesta.status === 429) return null; // Se llegó al límite de aperturas por hora.
	}
	return null;
}

/** Igual que la del sitio: 320 px de ancho, a partir del PDF ya limpio. Si falla, se puede crear desde /revision. */
async function crearMiniatura(id: string): Promise<boolean> {
	const temporal = mkdtempSync(join(tmpdir(), 'apuntes-'));
	try {
		const contenido = await bajar(id);
		if (!contenido) return false;
		const pdf = join(temporal, 'material.pdf');
		writeFileSync(pdf, contenido);
		const imagen = ejecutar(['pdftoppm', '-jpeg', '-jpegopt', 'quality=75', '-singlefile', '-scale-to-x', '320', '-scale-to-y', '-1', '-x', '0', '-y', '0', '-W', '320', '-H', '480', pdf]);
		if (!imagen?.length) return false;
		const cuerpo = new FormData();
		cuerpo.append('imagen', new Blob([imagen as BlobPart], { type: 'image/jpeg' }), 'miniatura.jpg');
		return (await pedir('PUT', `/api/material/${id}/miniatura`, cuerpo)).error === undefined;
	} catch {
		return false;
	} finally {
		rmSync(temporal, { recursive: true });
	}
}

// ---- Comandos ----

async function guardarSesion() {
	const oculto = process.stdin.isTTY;
	if (oculto) {
		console.log(`En ${SITIO}, con tu sesión abierta: F12 → Aplicación (o Almacenamiento) → Cookies → ${COOKIE}. Copiá el valor.`);
		process.stdout.write('Pegalo acá y apretá Enter (no se ve): ');
		Bun.spawnSync(['stty', '-echo'], { stdin: 'inherit' });
	}
	let valor = '';
	try {
		for await (const linea of console) {
			valor = linea.trim();
			break;
		}
	} finally {
		if (oculto) Bun.spawnSync(['stty', 'echo'], { stdin: 'inherit' });
	}
	valor = valor.replace(new RegExp(`^${COOKIE.replace('.', '\\.')}=`), '');
	if (!/^[\w-]+$/.test(valor)) throw new Aviso('\nEso no parece el valor de la cookie.');
	mkdirSync(CONFIGURACION, { recursive: true, mode: 0o700 });
	writeFileSync(ARCHIVO_SESION, valor, { mode: 0o600 });
	const { id } = await elegirCarrera().catch((error) => {
		// Con varias carreras también sirve.
		if (error instanceof Aviso && error.message.startsWith('Elegí')) return { id: 'varias carreras' };
		rmSync(ARCHIVO_SESION);
		throw error;
	});
	console.log(`\nListo: la sesión sirve para revisar ${id}. Quedó en ${ARCHIVO_SESION}.`);
}

async function preparar(carpeta: string, pedida?: string) {
	const carrera = await elegirCarrera(pedida);
	const planes = await obtenerPlanes(carrera.id);
	const ruta = join(carpeta, NOMBRE_LOTE);
	const lote: Lote = existsSync(ruta) ? abrirLote(carpeta) : { carreraId: carrera.id, items: [] };
	if (lote.carreraId !== carrera.id) throw new Aviso(`El lote que ya está en la carpeta es de ${lote.carreraId}.`);

	// Si ya había un lote, conserva lo decidido y suma lo nuevo.
	const usados = new Set(lote.items.flatMap(({ archivos }) => archivos));
	const rutas = recorrer(carpeta);
	const vistos = new Map<string, string>();
	for (const archivos of agrupar(rutas.filter((una) => !usados.has(una)))) {
		const completa = ubicar(carpeta, archivos[0]);
		const esPdf = ES_PDF.test(archivos[0]);
		const paginas = esPdf ? Number(/^Pages:\s+(\d+)/m.exec(aTexto(ejecutar(['pdfinfo', completa])))?.[1]) || null : archivos.length;
		const hash = archivos.map(hashDe(carpeta)).join();
		const igual = vistos.get(hash);
		vistos.set(hash, archivos[0]);
		lote.items.push({
			archivos,
			paginas,
			alertas: esPdf ? buscarAlertas(aTexto(ejecutar(['pdftotext', '-layout', completa, '-']))) : [],
			plan: null,
			materia: null,
			tipo: null,
			titulo: null,
			anio: null,
			carpeta: null,
			revisadas: 0,
			decision: igual ? 'omitir' : null,
			nota: igual ? `Es igual a ${igual}.` : null,
		});
	}
	guardarJson(ruta, lote);

	console.log(`Lote: ${ruta} (${lote.items.length} materiales, ${lote.items.filter(({ decision }) => !decision).length} sin decidir)`);
	const afuera = rutas.filter((una) => SIN_CONVERTIR.test(una));
	if (afuera.length > 0) console.log(`\nHay que pasarlos a PDF o JPG antes, no están en el lote:\n${afuera.map((uno) => `- ${uno}`).join('\n')}`);
	console.log(`\nMaterias de ${carrera.nombre}:`);
	for (const plan of planes) {
		console.log(`\nPlan ${plan.plan}${plan.vigente ? ' (vigente)' : ''}`);
		for (const { codigo, nombre, anio } of plan.materias) console.log(`- ${codigo} ${nombre}${anio ? ` (${anio}.º año)` : ''}`);
	}
}

async function mostrarMateria(codigo: string, pedida?: string) {
	const { id } = await elegirCarrera(pedida);
	const materiales = await obtener<MaterialPublicado[]>(`/api/material?carreraId=${encodeURIComponent(id)}&codigo=${encodeURIComponent(codigo)}`);
	if (materiales.length === 0) console.log('Todavía no hay nada publicado.');
	for (const { tipo, carpeta, titulo, anio, paginas } of materiales)
		console.log(`- ${tipo} · ${carpeta ? `[${carpeta}] ` : ''}${titulo}${anio ? ` (${anio})` : ''} · ${paginas} págs.`);
}

async function mostrarTabla(carpeta: string) {
	const lote = abrirLote(carpeta);
	const planes = await obtenerPlanes(lote.carreraId);
	const errores = validar(lote, planes);
	for (const item of lote.items)
		if (item.decision !== 'omitir' && pesar(carpeta, item) > MAXIMO_ENVIO) errores.push(`${item.archivos[0]}: pesa más de 25 MB. Hay que dividirlo.`);
	if (errores.length > 0) throw new Aviso(`Falta corregir el lote:\n${errores.map((uno) => `- ${uno}`).join('\n')}`);

	console.log(armarTabla(lote, planes));
	const gasto = lote.items
		.filter(({ decision, resultado }) => decision !== 'omitir' && !resultado?.id)
		.reduce((total, item) => total + calcularGasto(pesar(carpeta, item), item.decision!), 0);
	console.log(`\nSitio: ${SITIO} · Salida estimada de la API: ${Math.ceil(gasto / MB)} MB (hasta ${TOPE_DIARIO / MB} por día; si no entra, sigue otro día).`);
	console.log(`Código de este lote: ${calcularCodigo(SITIO, lote, hashDe(carpeta))}`);
}

const estaTerminado = ({ resultado }: Item) =>
	resultado?.estado === 'para revisar' || resultado?.estado === 'repetido' || (resultado?.estado === 'publicado' && resultado.miniatura === true);

async function publicar(carpeta: string, codigo?: string) {
	const lote = abrirLote(carpeta);
	const errores = validar(lote, await obtenerPlanes(lote.carreraId));
	if (errores.length > 0 || codigo !== calcularCodigo(SITIO, lote, hashDe(carpeta)))
		throw new Aviso('El código no coincide: el lote o algún archivo cambió después del OK. Corré «tabla» y pedí el OK de nuevo.');

	// Lo dudoso va al final, porque ocupa lugar entre los 20 archivos sin revisar que admite la API.
	const faltan = lote.items
		.filter((item) => item.decision !== 'omitir' && !estaTerminado(item))
		.sort((a, b) => Number(a.decision === 'dudoso') - Number(b.decision === 'dudoso'));
	let conocidos = new Set((await obtener<Aporte[]>('/api/material/mios')).map(({ id }) => id));
	const anotar = (item: Item, resultado: Resultado) => {
		item.resultado = resultado;
		guardarJson(join(carpeta, NOMBRE_LOTE), lote);
	};

	let corte: string | null = null;
	for (const [indice, item] of faltan.entries()) {
		const nombre = `[${indice + 1}/${faltan.length}] ${item.titulo ?? item.archivos[0]}`;
		const titulo = item.titulo?.trim() || null;
		let id = item.resultado?.id;

		if (!id) {
			const gasto = calcularGasto(pesar(carpeta, item), item.decision!);
			if (!ES_LOCAL && leerConsumo() + gasto > TOPE_DIARIO) {
				corte = 'Se llegó al tope de salida de la API por hoy. La cuenta empieza de nuevo a las 21: corré lo mismo después y sigue desde acá.';
				break;
			}
			const cuerpo = new FormData();
			cuerpo.append('carreraId', lote.carreraId);
			cuerpo.append('planNumero', item.plan!);
			cuerpo.append('materiaCodigo', item.materia!);
			if (titulo) cuerpo.append('titulo', titulo);
			// Sin el nombre original, que puede tener datos personales.
			for (const archivo of item.archivos) cuerpo.append('archivos', new Blob([readFileSync(ubicar(carpeta, archivo))]), 'archivo');

			// Si se corta la conexión puede haber llegado igual: lo dice la lista de abajo.
			const respuesta = await pedir('POST', '/api/material', cuerpo).catch((error): Respuesta => {
				if (error instanceof Aviso) throw error;
				return { estado: 0, datos: null, error: 'Se cortó la conexión.' };
			});
			if (respuesta.estado === 409 && !respuesta.error!.startsWith('Ya tenés')) {
				anotar(item, { estado: 'repetido', detalle: respuesta.error });
				console.log(`${nombre}: ${respuesta.error}`);
				continue;
			}
			if (respuesta.estado !== 0 && respuesta.error !== undefined) {
				anotar(item, { estado: 'error', detalle: respuesta.error });
				console.log(`${nombre}: ${respuesta.error}`);
				// 409: demasiados sin revisar. 503: la API no puede guardar.
				if ([409, 503].includes(respuesta.estado)) {
					corte = respuesta.error;
					break;
				}
				continue;
			}
			if (!ES_LOCAL) guardarJson(ARCHIVO_CONSUMO, { dia: hoy(), bytes: leerConsumo() + gasto });
			const aportes = await obtener<Aporte[]>('/api/material/mios');
			id = encontrarNuevo(conocidos, aportes, titulo) ?? undefined;
			conocidos = new Set(aportes.map((uno) => uno.id));
			if (!id) {
				const detalle = respuesta.error ?? 'Se subió, pero no se pudo reconocer: queda en /revision.';
				anotar(item, { estado: respuesta.error ? 'error' : 'para revisar', detalle });
				console.log(`${nombre}: ${detalle}`);
				continue;
			}
			anotar(item, { id, estado: 'subido' });
		}

		if (item.decision === 'dudoso') {
			anotar(item, { id, estado: 'para revisar' });
			console.log(`${nombre}: subido, falta que lo mires en ${SITIO}/revision`);
			continue;
		}
		if (item.resultado?.estado !== 'publicado') {
			const { estado, error } = await pedir('POST', `/api/material/${id}/aprobar`, {
				tipo: item.tipo,
				titulo,
				anio: item.anio,
				carpeta: item.carpeta?.trim() || null,
			});
			if (error !== undefined) {
				anotar(item, { id, estado: 'subido', detalle: error });
				console.log(`${nombre}: subido, pero no se aprobó. ${error}`);
				// 507: no queda lugar en R2.
				if ([503, 507].includes(estado)) {
					corte = error;
					break;
				}
				continue;
			}
			anotar(item, { id, estado: 'publicado', miniatura: false });
		}
		const conMiniatura = await crearMiniatura(id);
		anotar(item, { id, estado: 'publicado', miniatura: conMiniatura });
		console.log(`${nombre}: publicado${conMiniatura ? '' : ', sin vista previa (se crea desde /revision, en «Ya revisados»)'}`);
	}

	if (corte) console.log(`\nSe cortó: ${corte}`);
	const cuenta = Object.groupBy(lote.items.filter(({ decision }) => decision !== 'omitir'), ({ resultado }) => resultado?.estado ?? 'sin subir');
	console.log(`\n${Object.entries(cuenta).map(([estado, items]) => `${estado}: ${items!.length}`).join(' · ')}`);
	if (cuenta.error || cuenta.subido || cuenta['sin subir']) process.exitCode = 1;
}

const AYUDA = `Uso: bun scripts/subir-apuntes.ts <comando>

  sesion                          Guarda tu sesión del sitio. Correlo vos, en tu terminal.
  preparar <carpeta>              Arma ${NOMBRE_LOTE} y muestra las materias.
  materia <código>                Lo que ya está publicado en una materia.
  tabla <carpeta>                 Controla el lote, lo muestra y da el código para el OK.
  publicar <carpeta> --ok <código>

  --carrera <id>                  Si podés revisar más de una carrera.`;

async function principal(argumentos: string[]) {
	const opciones: Record<string, string> = {};
	const sueltos: string[] = [];
	for (let i = 0; i < argumentos.length; i++) {
		if (argumentos[i].startsWith('--')) opciones[argumentos[i].slice(2)] = argumentos[++i];
		else sueltos.push(argumentos[i]);
	}
	const [comando, valor] = sueltos;
	if (!ES_LOCAL && !SITIO.startsWith('https:')) throw new Aviso('APUNTES_URL tiene que ser https.');
	if (comando === 'sesion') return guardarSesion();
	if (!valor || !['preparar', 'materia', 'tabla', 'publicar'].includes(comando)) throw new Aviso(AYUDA);
	if (comando === 'materia') return mostrarMateria(valor, opciones.carrera);
	const carpeta = resolve(valor);
	if (!existsSync(carpeta) || !statSync(carpeta).isDirectory()) throw new Aviso(`No existe la carpeta ${basename(carpeta)}.`);
	if (comando === 'preparar') return preparar(carpeta, opciones.carrera);
	return comando === 'tabla' ? mostrarTabla(carpeta) : publicar(carpeta, opciones.ok);
}

if (import.meta.main) {
	try {
		await principal(process.argv.slice(2));
	} catch (error) {
		if (!(error instanceof Aviso)) throw error;
		console.error(error.message);
		process.exitCode = 1;
	}
}
