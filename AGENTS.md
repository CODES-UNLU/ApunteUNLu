## Proyecto

ApunteUNLu es una web para subir y compartir **apuntes**, **parciales viejos** y **finales** de la Licenciatura en Sistemas de la UNLu (Universidad Nacional de Luján).

- Lo desarrolla el **CODES** (Centro Organizado de Estudiantes de Sistemas · UNLu).
- De momento solo cubre la **Licenciatura en Sistemas**; el material se organiza por materia.
- La interfaz y los textos visibles para el usuario van en **español**.

Es un monorepo:

- `apps/web`: sitio en Astro 7 y Tailwind CSS 4 (vía `@tailwindcss/vite`).
- `apps/api`: API en ASP.NET Core (.NET 10 LTS, C#).
- `packages/shared` (`@apunteunlu/shared`): tipos TypeScript de las respuestas de la API. Si cambia un DTO de `apps/api/DTOs`, actualizar su tipo acá.

Más detalles en `README.md`.

## Reglas para agentes

Estas reglas aplican siempre, sin excepción, a cualquier agente que trabaje en este repositorio.

### Gestor de paquetes y runtime: Bun

- Usar **siempre `bun`** para instalar dependencias, ejecutar scripts y gestionar paquetes.
- **Nunca usar `pnpm`, `npm`, `npx`, `yarn`, `node` ni otras herramientas de Node.js por defecto.** Si una herramienta necesita ejecutarse, usar `bun run <script>` (scripts de `package.json`), `bun <archivo>` (ejecutar archivos JS/TS) o `bunx <paquete>` (binarios locales o ejecución puntual).
- No crear ni modificar `pnpm-lock.yaml`, `package-lock.json`, `yarn.lock` ni similares; el lockfile del proyecto es `bun.lock`, uno solo en la raíz.
- Bun administra solo JavaScript/TypeScript. En `apps/api` se usa `dotnet`, y los paquetes se agregan con NuGet (`dotnet add apps/api package <paquete>`).

### Versiones: preferir LTS

- Usar versiones con soporte largo (LTS / LTSC) siempre que la herramienta las ofrezca. En .NET, solo versiones LTS; la del SDK se fija en `global.json`.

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
