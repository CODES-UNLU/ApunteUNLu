## Proyecto

**Apuntes** es una web para subir y compartir **apuntes**, **parciales viejos** y **finales** de cualquier carrera de la UNLu (Universidad Nacional de Luján).

- Lo desarrolla el **CODES** (Centro Organizado de Estudiantes de Sistemas · UNLu).
- El material se organiza por **carrera** y materia. Cada carrera la administra su **centro de estudiantes**, que elige si participa: sin centro a cargo, la carrera figura en el listado pero no se abre.
- Hoy la única abierta es la **Licenciatura en Sistemas**, a cargo del CODES. El listado está en la base (tabla `Carreras`) y lo mantiene el rol `administrador` desde `/panel`; `apps/web/src/data/carreras.ts` conserva el ícono. **Una carrera está abierta solo si tiene un centro activo a cargo** (`CentrosCarreras`). Un centro representa a sus carreras en todas las sedes (`TodasLasSedes`, como el CODES) o solo en algunas, así que una carrera puede tener varios centros. No agregar centros ni materias sin confirmación.
- Los **planes de estudio** (`PlanesEstudio`, `MateriasPlanes`) están en la base y se cargan enteros con un JSON desde `/panel`; no escribir materias en el código. Conviven el vigente y los anteriores que todavía se cursan. Las **equivalencias van solo del plan anterior al nuevo**, nunca al revés. Formato y reglas en `docs/planes-y-equivalencias.md`; si cambia el formato, actualizar también `docs/prompt-plan.md`.
- La afiliación de un centro la pide **solo su presidencia o vicepresidencia**. A los estudiantes se les sugiere pedírselo a su centro, nunca escribir ellos la solicitud. Para acreditar identidad y cargo se pueden pedir sede, documento y legajo: solo para esa verificación, nunca se publican.
- La plataforma es **solo para la UNLu** y se mantiene así. No generalizarla para otras universidades ni aceptar pull requests de ese estilo: quien quiera hacerlo usa un fork (Licencia MIT), a su cargo. No quitar ese aviso del `README.md`, `CONTRIBUTING.md`, el inicio ni los términos.
- La interfaz y los textos visibles para el usuario van en **español**.

Es un monorepo:

- `apps/web`: sitio en Astro 7 y Tailwind CSS 4 (vía `@tailwindcss/vite`).
- `apps/api`: API en ASP.NET Core (.NET 10 LTS, C#) con PostgreSQL, Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL`) y ASP.NET Core Identity.
- `packages/shared` (`@apunteunlu/shared`): tipos TypeScript de las respuestas de la API. Si cambia un DTO de `apps/api/DTOs`, actualizar su tipo acá.

Más detalles en `README.md`.

## Reglas para agentes

Estas reglas aplican siempre, sin excepción, a cualquier agente que trabaje en este repositorio.

### Diseño: Mobile First (ULTRA IMPORTANTE)

- **Toda la interfaz se diseña y se programa primero para celular** y después se escala a tablet y computadora. Nunca al revés.
- Los estilos sin prefijo son los del celular. Los prefijos `sm:`, `md:`, `lg:` y `xl:` solo **agregan o ajustan** para pantallas más grandes. No usar `max-sm:`, `max-md:` ni similares para "arreglar" el celular después.
- Ninguna función puede existir solo en escritorio ni depender de `hover`.
- Los controles táctiles miden al menos 44 px de alto (`min-h-11`) y los campos de formulario usan texto de 16 px o más, para que iOS no haga zoom.
- Antes de dar por terminado un cambio visual, revisarlo **primero a 360 px de ancho**, sin desplazamiento horizontal, y después en tablet y escritorio.
- La referencia visual son las Aulas Virtuales de la UNLu (`platdig.unlu.edu.ar`), también en su versión para celular.

### Nombre e identidad: no es un sitio oficial

- El sitio se llama **Apuntes**. No mencionar a la UNLu en el nombre, el logo, los títulos (`<title>`, `h1`) ni la barra superior. `ApunteUNLu` queda solo como nombre técnico del repositorio y de los paquetes.
- Todas las páginas tienen que mostrar que **no es un sitio oficial de la UNLu** (`AvisoNoOficial.astro`, incluido en el pie). No quitarlo ni achicarlo.
- En la primera visita, un modal muestra ese aviso y los términos, y bloquea el sitio hasta que se aceptan. Toda página nueva usa `Layout.astro`, que ya lo incluye; solo `/terminos` queda exenta.
- **El ingreso es obligatorio**, solo con Google, desde `/ingresar`. `Layout.astro` pide sesión en todas las páginas; solo `/ingresar` y `/terminos` se ven sin ella. Ese control es visual: todo material o dato que no sea público lo tiene que proteger la API.
- El texto de los términos está en `TextoTerminos.astro`. Si cambia, actualizar la versión y la fecha en `apps/web/src/data/terminos.ts`. **Se aceptan una sola vez por navegador**: cambiar la versión no los vuelve a pedir. Si se agregan cuentas, subida de archivos, analíticas u otros servicios que usen datos, hay que actualizar los términos en el mismo cambio.
- Donde se suba material tiene que verse `AvisoDatosPersonales.astro`, **antes** del formulario: no se aceptan datos personales ni nada que identifique a alguien.
- El sitio promete borrar los datos ocultos (metadatos) de los archivos. La subida de archivos **no se puede habilitar sin eso**: el servidor los elimina (autor, ubicación, etc.) antes de publicar, y si falla, el archivo no se publica.
- El circuito de subida y revisión, y los tres almacenamientos (Azure para lo pendiente, R2 para lo publicado, Google Drive para lo archivado), están en `docs/subida-de-material.md`. Quien revisa y quien lee nunca ven quién subió el material. **PDFsharp no se actualiza más allá de la 6.2** (MIT): desde la 6.5 es AGPL o comercial.
- La única dirección del sitio es `apuntes.codesunlu.com.ar` (`DIRECCION` en `apps/web/src/data/terminos.ts`). Se muestra en el pie y en los términos para reconocer copias falsas; no quitarla.
- No usar el escudo, el logo ni imágenes de la UNLu.
- El centro de estudiantes se escribe **CODES**, nunca `CODES++`.

### Íconos: Lucide

- Usar siempre los íconos de `@lucide/astro`, importados de a uno: `import House from '@lucide/astro/icons/house'`. No dibujar SVG a mano ni sumar otra librería.
- El ícono de cada materia está en la base (`MateriasPlanes.Icono`) y lo elige la IA en el JSON del plan. No escribirlos en el código: se ven con `ponerIcono` (`apps/web/src/scripts/iconos.ts`).
- Son decorativos: el texto accesible va en el enlace o botón.

### Gestor de paquetes y runtime: Bun

- Usar **siempre `bun`** para instalar dependencias, ejecutar scripts y gestionar paquetes.
- **Nunca usar `pnpm`, `npm`, `npx`, `yarn`, `node` ni otras herramientas de Node.js por defecto.** Si una herramienta necesita ejecutarse, usar `bun run <script>` (scripts de `package.json`), `bun <archivo>` (ejecutar archivos JS/TS) o `bunx <paquete>` (binarios locales o ejecución puntual).
- No crear ni modificar `pnpm-lock.yaml`, `package-lock.json`, `yarn.lock` ni similares; el lockfile del proyecto es `bun.lock`, uno solo en la raíz.
- Bun administra solo JavaScript/TypeScript. En `apps/api` se usa `dotnet`, y los paquetes se agregan con NuGet (`dotnet add apps/api package <paquete>`).

### Versiones: preferir LTS

- Usar versiones con soporte largo (LTS / LTSC) siempre que la herramienta las ofrezca. En .NET, solo versiones LTS; la del SDK se fija en `global.json`.

### Hosting: planes gratuitos

- **Web:** Cloudflare Workers (`apuntes-unlu`, en `wrangler.jsonc`). `apps/web/worker.js` pasa `/api` a la API. Cada archivo del sitio puede pesar hasta 25 MiB.
- **API:** Azure App Service (`unluapunte`), **plan gratuito F1**. Al fusionar a `main` se publica y aplica las migraciones al arrancar.
- **Archivos:** Azure Blob Storage, Cloudflare R2 y, para lo archivado, el Google Drive personal de quien mantiene el proyecto. La API usa solo el permiso `drive.file`, que no deja ver el resto de la cuenta: no pedir uno más amplio ni quitar el tope diario de lo que se mueve.
- El F1 **no tiene Always On** (la API se duerme sin uso) y limita la CPU a 60 minutos por día, la memoria a 1 GB y la salida a 165 MB. No proponer funciones que necesiten un plan pago ni tareas que dependan de una hora exacta, y evitar que la API procese o transfiera de más: los PDF se leen con enlaces que vencen, directo de R2 o de Azure Blob Storage, nunca a través de la API.
- R2 cobra lo que pasa de su cuota gratuita y no permite un tope de gasto. **No quitar el tope de 9,5 GB ni el límite de aperturas** (`docs/subida-de-material.md`).

### Usuarios y base de datos: PostgreSQL + EF Core + ASP.NET Core Identity

- La base de datos es **PostgreSQL**, accedida con **Entity Framework Core** (`Npgsql.EntityFrameworkCore.PostgreSQL`) y migraciones en `apps/api/Data/Migrations`.
- La gestión de usuarios, roles base y vínculos de cuentas externas (Google, en `AspNetUserLogins`) usa **ASP.NET Core Identity** (`Usuario : IdentityUser<Guid>` en `AppDbContext`), incluso si hoy el acceso es solo con Google y sin contraseñas. No reemplazarlo por una tabla propia fuera de Identity.
- La sesión usa **cookies `HttpOnly`** gestionadas por la API (sin JWT para la web). En la API, las respuestas sin sesión o sin permiso devuelven `401` / `403`, nunca redirecciones HTML.
- Toda cuenta nueva entra con el rol `estudiante` (`Roles.Estudiante`). El rol global `administrador` (`Roles.Administrador`) es el rango más alto y se asigna a mano en la base. Los centros, sus sedes y sus miembros están en `Centros`, `Sedes` y `MiembrosCentros`: el `administrador` asigna la presidencia y la vicepresidencia, y ellas administran a los miembros de su centro y ven en `/registro` quién revisó cada material de sus carreras (nunca quién lo subió). Nadie se suma sin aceptar: se crea una `InvitacionCentro`, que no da permisos y se responde en `/notificaciones`. La administración **por carrera** no usa roles globales de Identity: se guarda en la tabla `AdministradoresCarreras` (`UsuarioId`, `CarreraId`).
- `dotnet-ef` está registrado como herramienta local en `dotnet-tools.json`. Para crear o aplicar migraciones usar `dotnet tool restore` y `dotnet ef ... --project apps/api`.

### Commits: Conventional Commits en español

- Todos los commits siguen la especificación [Conventional Commits](https://www.conventionalcommits.org/es/v1.0.0/): `tipo(ámbito opcional): descripción`.
- La **descripción, el cuerpo y el pie** del commit se escriben **en español**.
- Tipos permitidos: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
- La descripción va en modo imperativo, en minúsculas y sin punto final. Ejemplo: `feat(ui): agregar integración de Tailwind CSS`.
- Los cambios incompatibles se marcan con `!` después del tipo o con un pie `BREAKING CHANGE:`.

## Desarrollo

Todos los comandos se ejecutan desde la raíz. Iniciar el servidor de desarrollo de la web en segundo plano:

```
bun run astro dev --background
```

Gestionar el servidor en segundo plano con `bun run astro dev stop`, `bun run astro dev status` y `bun run astro dev logs`.

La API se inicia con `bun run dev:api` y se compila con `bun run build:api`. En desarrollo, la web redirige `/api` a `http://localhost:5119`.

## Documentation

Full documentation: https://docs.astro.build

Consult these guides before working on related tasks:

- [Adding pages, dynamic routes, or middleware](https://docs.astro.build/en/guides/routing/)
- [Working with Astro components](https://docs.astro.build/en/basics/astro-components/)
- [Using React, Vue, Svelte, or other framework components](https://docs.astro.build/en/guides/framework-components/)
- [Adding or managing content](https://docs.astro.build/en/guides/content-collections/)
- [Adding styles or using Tailwind](https://docs.astro.build/en/guides/styling/)
- [Supporting multiple languages](https://docs.astro.build/en/guides/internationalization/)
