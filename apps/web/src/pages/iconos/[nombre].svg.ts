// Un archivo por cada ícono de Lucide, porque el de cada materia se elige en la base y no se conoce al compilar.
// Se usan con <use href="/iconos/database.svg#i">, así toman el color y el grosor de donde se ponen.
import type { APIRoute, GetStaticPaths } from 'astro';

type Nodo = [etiqueta: string, atributos: Record<string, string>];

const archivos = import.meta.glob<string>('../../../node_modules/@lucide/astro/src/icons/*.ts', {
	query: '?raw',
	import: 'default',
	eager: true,
});

export const getStaticPaths = (() => {
	const iconos = Object.values(archivos).flatMap((codigo) => {
		const datos = codigo.match(/iconData: LucideIconData = (\{.*\});/)?.[1];
		if (!datos) return []; // El índice.
		const { name, node } = JSON.parse(datos) as { name: string; node: Nodo[] };
		return { params: { nombre: name }, props: { node } };
	});
	// Si Lucide cambia el formato de sus archivos, tiene que fallar la compilación y no quedar el sitio sin íconos.
	if (iconos.length < 1000) throw new Error('No se pudieron leer los íconos de Lucide.');
	return iconos;
}) satisfies GetStaticPaths;

export const GET: APIRoute<{ node: Nodo[] }> = ({ props }) => {
	const partes = props.node.map(
		([etiqueta, atributos]) =>
			`<${etiqueta} ${Object.entries(atributos)
				.map(([nombre, valor]) => `${nombre}="${valor}"`)
				.join(' ')}/>`,
	);
	return new Response(
		`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><g id="i">${partes.join('')}</g></svg>`,
		{ headers: { 'Content-Type': 'image/svg+xml' } },
	);
};
