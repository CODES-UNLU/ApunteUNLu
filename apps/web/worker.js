// Proxy de /api/* hacia la API en Azure para mantener todo bajo el mismo dominio
// (cookies HttpOnly + SameSite=Lax sin CORS). El resto lo sirven los assets estáticos.
export default {
	async fetch(request, env) {
		const url = new URL(request.url);

		if (url.pathname === '/api' || url.pathname.startsWith('/api/')) {
			const apiOrigin = env.API_ORIGIN || 'https://unluapunte.azurewebsites.net';
			const destino = new URL(url.pathname + url.search, apiOrigin);
			const headers = new Headers(request.headers);
			headers.set('Host', destino.host);
			headers.set('X-Forwarded-Host', url.host);
			headers.set('X-Forwarded-Proto', url.protocol.slice(0, -1));

			return fetch(destino, {
				method: request.method,
				headers,
				body: request.method === 'GET' || request.method === 'HEAD' ? undefined : request.body,
				redirect: 'manual',
			});
		}

		return env.ASSETS.fetch(request);
	},
};
