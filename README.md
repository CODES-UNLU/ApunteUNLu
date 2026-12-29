# Apuntes

> **Este proyecto no es oficial de la UNLu.** Es independiente y lo hacen estudiantes. La Universidad Nacional de Luján no lo administra ni revisa su contenido.

Plataforma para subir y compartir **apuntes**, **parciales viejos** y **finales** de las carreras de la Universidad Nacional de Luján (UNLu).

Proyecto desarrollado por el **CODES** (Centro Organizado de Estudiantes de Sistemas · UNLu).

# ⚠️ Solo para la UNLu

**Esta plataforma es solo para la Universidad Nacional de Luján, y se va a mantener así.** No está pensada para otras universidades.

**No aceptamos pull requests para adaptarla a otras universidades.**

<a id="otras-universidades"></a>

### ¿Querés usarla en otra universidad?

El código tiene [Licencia MIT](LICENSE): podés hacer un fork y adaptarlo.

- **La adaptación queda a tu cargo.** Tenés que ajustarla a los requisitos, las normas y las leyes que correspondan a tu universidad, y mantenerla vos.
- **No es un proyecto nuestro.** El CODES no revisa, no avala ni da soporte a los forks y las copias.
- **Usá otro nombre y tus propios datos de contacto**, para que nadie confunda tu sitio con este.

### Copias y usos malintencionados

El código es público y cualquiera puede copiarlo, también para hacer un sitio falso que engañe a la gente y le robe datos. **El CODES no se hace responsable por el uso que terceros hagan del código**, sea el original o una versión modificada. Si encontrás una copia que se hace pasar por este sitio, no cargues tus datos y avisanos a `contacto@codesunlu.com.ar`.

### Única dirección

La única dirección de Apuntes es **<https://apuntes.codesunlu.com.ar>**. Cualquier otra es una copia que no administramos.

## 📌 Alcance

- Abarca todas las carreras de pregrado y grado. El material se organiza por carrera y materia.
- Cada carrera la administra su centro de estudiantes, que elige si participa. Hoy está abierta la **Licenciatura en Sistemas**, a cargo del CODES.
- Los estudiantes suben material y el centro a cargo de la carrera lo revisa antes de publicarlo. El circuito y los almacenamientos están en [`docs/subida-de-material.md`](docs/subida-de-material.md).
- Tipos de material: apuntes, parciales resueltos o tomados y finales.

## 🛠️ Tecnologías

| Tecnología | Para qué se usa | Dónde está |
| :--- | :--- | :--- |
| [Astro](https://astro.build) 7 | Framework del sitio. Genera páginas estáticas en `apps/web/dist/`. | `apps/web/src/pages/`, `apps/web/src/layouts/` |
| [Tailwind CSS](https://tailwindcss.com) 4 (vía `@tailwindcss/vite`) | Estilos con clases utilitarias. La paleta y las fuentes se definen como tokens en `@theme`. | `apps/web/src/styles/global.css` |
| [Roboto](https://fonts.google.com/specimen/Roboto) y [Roboto Condensed](https://fonts.google.com/specimen/Roboto+Condensed) | Tipografía de texto y de títulos, desde Google Fonts. | `apps/web/src/layouts/Layout.astro` |
| [Lucide](https://lucide.dev) (vía `@lucide/astro`) | Todos los íconos del sitio. | Se importan en cada componente |
| [ASP.NET Core](https://learn.microsoft.com/aspnet/core) (.NET 10 LTS) | API / backend, en C#. | `apps/api/` |
| [Bun](https://bun.sh) | Gestor de paquetes y runtime. El lockfile es `bun.lock`. | `bun.lock` |

Es un monorepo: Bun administra los paquetes de JavaScript/TypeScript (workspaces) y `dotnet` administra la API con NuGet.

Requisitos: **Bun 1.4.5 o superior** y, para trabajar en la API, el **SDK de .NET 10**.

En Arch y derivados, el SDK no incluye lo necesario para compilar ASP.NET Core; hay que instalar también el targeting pack:

```sh
sudo pacman -S dotnet-sdk-10.0 aspnet-runtime-10.0 aspnet-targeting-pack-10.0
```

## 🔐 Inicio de sesión y roles

El ingreso es obligatorio: sin sesión solo se ven `/ingresar` y `/terminos`. Se entra solo con Google, y la sesión la maneja la API con una cookie `HttpOnly`. Al entrar, un modal pide a cada estudiante las carreras que cursa y, si lo sabe, el plan de cada una. Las materias se abren en ese plan.

| Rol | Qué puede hacer |
| :--- | :--- |
| `estudiante` | Lo recibe toda cuenta nueva |
| `administrador` | El rango más alto. Desde `/panel` administra las carreras, sus planes de estudio, los centros y las sedes, y asigna la presidencia y la vicepresidencia de cada centro |

Además, cada centro de estudiantes tiene su presidencia, su vicepresidencia y sus miembros. Todos revisan el material de sus carreras desde `/revision`. Las dos primeras invitan y quitan miembros desde `/miembros`, y ven quién revisó cada archivo en `/registro`. Cada invitación aparece en `/notificaciones` y hay que aceptarla para ser parte del centro. Una carrera está abierta solo si tiene un centro activo a cargo. Un centro puede representar a sus carreras en todas las sedes, como el CODES, o solo en algunas: una carrera puede tener varios centros, según la sede.

El rol `administrador` se asigna a mano en la base, a una cuenta que ya haya entrado alguna vez. Después, esa persona tiene que cerrar sesión y volver a entrar:

```sql
INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id" FROM "AspNetUsers" u, "AspNetRoles" r
WHERE u."NormalizedEmail" = upper('persona@ejemplo.com') AND r."Name" = 'administrador';
```

Para entrar en desarrollo hacen falta credenciales propias de Google OAuth, con `http://localhost:4321/api/auth/google-callback` como dirección de retorno autorizada:

```sh
dotnet user-secrets set "Authentication:Google:ClientId" "<id>" --project apps/api
dotnet user-secrets set "Authentication:Google:ClientSecret" "<secreto>" --project apps/api
```

Las reglas de la etapa anterior están en [`docs/logica-actual.md`](docs/logica-actual.md).

## 🧞 Comandos

Se ejecutan desde la raíz del proyecto:

| Comando                 | Acción                                               |
| :---------------------- | :--------------------------------------------------- |
| `bun install`           | Instala las dependencias                             |
| `bun run dev`           | Inicia la web en `localhost:4321` |
| `bun run dev:api`       | Inicia la API en `localhost:5119`, con recarga       |
| `bun run build:api`     | Compila la API                                       |
| `bun run build`         | Genera el sitio de producción en `apps/web/dist/`    |
| `bun run preview`       | Previsualiza el build antes de desplegar             |
| `bun run test`          | Prueba la web y los scripts                          |
| `bun run test:api`      | Prueba que la API borre los datos ocultos            |
| `bun run check:agentes` | Verifica que `AGENTS.md` y `CLAUDE.md` sean idénticos |
| `bun run astro ...`     | Ejecuta comandos de la CLI de Astro                  |

En desarrollo, la web redirige `/api` a la API, así que el front puede llamar a rutas relativas como `/api/estado`.

## 🤖 Agentes de IA

El repo tiene dos archivos con las reglas para agentes, y **deben tener exactamente el mismo contenido**:

- `CLAUDE.md`: lo lee Claude Code.
- `AGENTS.md`: lo leen el resto de las herramientas de IA.

Para que no se desincronicen:

- `bun run check:agentes` (`scripts/check-agentes.mjs`) compara ambos archivos.
- Corre automáticamente antes de `bun run build` (en el script `prebuild`), así que el build falla si difieren.
- Para cambiar una regla, editá `CLAUDE.md` y copiá el archivo sobre `AGENTS.md`.

Con Claude Code, quien revisa una carrera puede subir una carpeta entera con `/subir-apuntes <carpeta>`. Ver [`docs/subida-de-material.md`](docs/subida-de-material.md#subir-una-carpeta-con-claude-code).

Las reglas principales son:

- El sitio se llama **Apuntes** y siempre aclara que no es oficial de la UNLu.
- Diseñar y programar la interfaz **Mobile First**: primero celular, después pantallas más grandes.
- Usar siempre **Bun**. Nunca `pnpm`, `npm`, `npx`, `yarn` ni `node`.
- Preferir versiones **LTS** de las herramientas.
- Los commits siguen **Conventional Commits en español**, por ejemplo `feat(inicio): agregar la página de inicio`.
- El servidor de desarrollo se inicia en segundo plano con `bun run astro dev --background`.

## 📁 Estructura

```text
/
├── apps/
│   ├── web/                # Sitio en Astro
│   │   ├── public/         # Archivos estáticos (favicon)
│   │   ├── src/
│   │   │   ├── components/ # Piezas reutilizables: Header, Navegacion, Tarjeta, Boton, etc.
│   │   │   ├── data/       # Carreras, términos y tipos de material
│   │   │   ├── layouts/    # Layout.astro: estructura común de las páginas
│   │   │   ├── pages/      # Rutas: cada archivo es una página
│   │   │   └── styles/     # global.css: fuentes y paleta de colores
│   │   └── astro.config.mjs
│   ├── api/                # API en ASP.NET Core
│   │   ├── Controllers/    # Endpoints
│   │   ├── DTOs/           # Formas de las respuestas
│   │   ├── Program.cs
│   │   └── Api.csproj
│   └── api-tests/          # Pruebas de la API
├── packages/
│   └── shared/             # Tipos TypeScript de las respuestas de la API
├── .claude/skills/         # Tareas para Claude Code
├── docs/                   # Planes de estudio, instrucciones para cargarlos y decisiones
├── scripts/
│   ├── check-agentes.mjs   # Verifica que AGENTS.md y CLAUDE.md sean iguales
│   └── subir-apuntes.ts    # Sube y aprueba una carpeta. Lo usa la skill /subir-apuntes
├── AGENTS.md               # Reglas para agentes de IA
├── CLAUDE.md               # Reglas para Claude Code
├── global.json             # Versión del SDK de .NET
└── package.json            # Workspaces y scripts
```

## 🤝 Contribuir

Leé [`CONTRIBUTING.md`](CONTRIBUTING.md) antes de abrir un pull request.

- No se aceptan cambios para adaptar la plataforma a otras universidades.
- Los commits siguen [Conventional Commits](https://www.conventionalcommits.org/es/v1.0.0/) en español (ver `CLAUDE.md`).
- Usar siempre `bun`; no se versiona `pnpm-lock.yaml`, `package-lock.json` ni `yarn.lock`.

## 🙌 Créditos

- **[Berna](https://github.com/Bernard2806)**: constructor de Apuntes. Impulsó una alternativa mejorada y actualizada para compartir apuntes y finales de la Licenciatura en Sistemas.
- **[Pri](https://github.com/PrisRedondo29)**: por el enorme trabajo de pensar y revisar todas las equivalencias entre los planes 17.13 y 17.14.
- **CODES** (Centro Organizado de Estudiantes de Sistemas · UNLu): desarrollo y mantenimiento de Apuntes.

Los planes y equivalencias están documentados en [`docs/planes-y-equivalencias.md`](docs/planes-y-equivalencias.md).

## 📄 Licencia

Este proyecto está bajo la [Licencia MIT](LICENSE). Copyright © 2026 CODES (Centro Organizado de Estudiantes de Sistemas · UNLu).
