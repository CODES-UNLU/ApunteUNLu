// Da permiso a la API para guardar lo archivado en un Google Drive. Se corre una sola vez, en la terminal propia:
//   bun scripts/autorizar-drive.ts
// Pide el cliente de Google Cloud (tipo «App de escritorio») y muestra las variables para Azure App Service.
// Pasos en docs/subida-de-material.md.

const id = prompt('ID de cliente:')?.trim();
const secreto = prompt('Secreto del cliente:')?.trim();
if (!id || !secreto) {
	console.error('Hacen falta los dos.');
	process.exit(1);
}

const alAzar = () => Buffer.from(crypto.getRandomValues(new Uint8Array(32))).toString('base64url');
const estado = alAzar();
const verificador = alAzar();
const desafio = new Bun.CryptoHasher('sha256').update(verificador).digest('base64url');

const { promise: codigo, resolve: recibir, reject: fallar } = Promise.withResolvers<string>();
const servidor = Bun.serve({
	hostname: '127.0.0.1',
	port: 0,
	fetch(pedido) {
		const { pathname, searchParams } = new URL(pedido.url);
		if (pathname !== '/' || searchParams.get('state') !== estado) return new Response('No encontrado', { status: 404 });
		const recibido = searchParams.get('code');
		if (recibido) recibir(recibido);
		else fallar(new Error(`Google no dio el permiso: ${searchParams.get('error')}`));
		return new Response('Listo. Ya podés cerrar esta pestaña y volver a la terminal.');
	},
});
const vuelta = `http://127.0.0.1:${servidor.port}`;

const direccion = new URL('https://accounts.google.com/o/oauth2/v2/auth');
direccion.search = new URLSearchParams({
	client_id: id,
	redirect_uri: vuelta,
	response_type: 'code',
	// Solo los archivos que crea la API, no el resto del Drive.
	scope: 'https://www.googleapis.com/auth/drive.file',
	access_type: 'offline',
	prompt: 'consent',
	state: estado,
	code_challenge: desafio,
	code_challenge_method: 'S256',
}).toString();
console.log(`\nAbrí esta dirección en esta computadora y entrá con la cuenta del Drive:\n\n${direccion}\n`);

try {
	const respuesta = await fetch('https://oauth2.googleapis.com/token', {
		method: 'POST',
		body: new URLSearchParams({
			grant_type: 'authorization_code',
			client_id: id,
			client_secret: secreto,
			redirect_uri: vuelta,
			code: await codigo,
			code_verifier: verificador,
		}),
	});
	const permiso = (await respuesta.json()) as { refresh_token?: string; error?: string; error_description?: string };
	if (!permiso.refresh_token) throw new Error(`Google no dio el permiso: ${permiso.error_description ?? permiso.error}`);
	console.log(`Cargá estas variables en Azure App Service. Son secretas: no las compartas ni las subas al repositorio.

Almacenamiento__Drive__ClientId=${id}
Almacenamiento__Drive__ClientSecret=${secreto}
Almacenamiento__Drive__RefreshToken=${permiso.refresh_token}`);
} catch (error) {
	console.error(error instanceof Error ? error.message : error);
	process.exitCode = 1;
} finally {
	await servidor.stop();
}
