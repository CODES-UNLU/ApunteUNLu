import type { CarreraListada, CentroAdministrado, Sede } from '@apunteunlu/shared';

/** Avisos entre las secciones del panel, para actualizar las opciones de las otras cuando algo cambia. */
interface Avisos {
	centros: CentroAdministrado[];
	sedes: Sede[];
	carreras: CarreraListada[];
}

export const avisar = <K extends keyof Avisos>(cual: K, datos: Avisos[K]) =>
	window.dispatchEvent(new CustomEvent(`panel:${cual}`, { detail: datos }));

export const alCambiar = <K extends keyof Avisos>(cual: K, hacer: (datos: Avisos[K]) => void) =>
	window.addEventListener(`panel:${cual}`, (evento) => hacer((evento as CustomEvent<Avisos[K]>).detail));

/** Cada sección se registra acá y `panel.astro` las carga juntas al confirmar el rol. */
export const secciones: (() => Promise<void>)[] = [];

export const valor = (formulario: HTMLFormElement, nombre: string) =>
	String(new FormData(formulario).get(nombre) ?? '');
