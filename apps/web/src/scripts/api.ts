/** Pide datos a la API. Falla si no responde bien. */
export async function obtener<T>(ruta: string): Promise<T> {
	const respuesta = await fetch(ruta);
	if (!respuesta.ok) throw new Error(`La API respondió ${respuesta.status}`);
	return respuesta.json();
}

/** Resultado de un envío: `datos` si salió bien (`null` si la respuesta no trae nada), o el `error` para mostrar. */
export type Resultado<T> = { datos: T; error?: undefined } | { datos?: undefined; error: string };

export async function enviar<T>(metodo: 'POST' | 'PUT' | 'DELETE', ruta: string, cuerpo?: object): Promise<Resultado<T>> {
	try {
		const respuesta = await fetch(ruta, {
			method: metodo,
			// Con archivos, el navegador arma el encabezado.
			headers: cuerpo && !(cuerpo instanceof FormData) ? { 'Content-Type': 'application/json' } : undefined,
			body: cuerpo instanceof FormData ? cuerpo : cuerpo && JSON.stringify(cuerpo),
		});
		if (respuesta.ok) {
			const texto = await respuesta.text();
			return { datos: texto ? JSON.parse(texto) : (null as T) };
		}
		if (respuesta.status === 401 || respuesta.status === 403) return { error: 'Tu cuenta no tiene permiso para hacer esto.' };
		if (respuesta.status === 413) return { error: 'Los archivos pesan demasiado.' };
		// `detail` son mensajes nuestros, en español. Los errores de formato no lo traen.
		const problema = await respuesta.json().catch(() => null);
		return { error: problema?.detail ?? 'No pudimos guardar. Revisá los datos y probá de nuevo.' };
	} catch {
		return { error: 'No pudimos guardar. Revisá tu conexión y probá de nuevo.' };
	}
}

/** Envía un formulario: bloquea el botón y muestra el resultado en `[data-resultado]`. Devuelve `null` si falló. */
export async function enviarFormulario<T>(
	formulario: HTMLFormElement,
	metodo: 'POST' | 'PUT',
	ruta: string,
	cuerpo: object,
	exito = 'Guardado.',
): Promise<T | null> {
	const boton = formulario.querySelector<HTMLButtonElement>('button:not([type="button"])')!;
	const resultado = formulario.querySelector<HTMLElement>('[data-resultado]')!;
	resultado.textContent = '';
	boton.disabled = true;
	const { datos, error } = await enviar<T>(metodo, ruta, cuerpo);
	boton.disabled = false;
	resultado.textContent = error ?? exito;
	return error === undefined ? datos! : null;
}

/** Copia el primer elemento de un `<template>`. */
export const clonar = <T extends Element>(plantilla: HTMLTemplateElement) =>
	(plantilla.content.cloneNode(true) as DocumentFragment).firstElementChild as T;
