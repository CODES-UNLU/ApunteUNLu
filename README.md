# ApunteUNLu

Plataforma para subir y compartir **apuntes**, **parciales viejos** y **finales** de la Licenciatura en Sistemas de la Universidad Nacional de Luján (UNLu).

Proyecto desarrollado por el **CODES** (Centro Organizado de Estudiantes de Sistemas · UNLu).

## 📌 Alcance

- De momento solo cubre la **Licenciatura en Sistemas**.
- El material se organiza por materia.
- Tipos de material: apuntes, parciales resueltos o tomados y finales.

## 🛠️ Tecnologías

| Tecnología | Para qué se usa | Dónde está |
| :--- | :--- | :--- |
| [Astro](https://astro.build) 7 | Framework del sitio. Genera páginas estáticas en `apps/web/dist/`. | `apps/web/src/pages/`, `apps/web/src/layouts/` |
| [Tailwind CSS](https://tailwindcss.com) 4 (vía `@tailwindcss/vite`) | Estilos con clases utilitarias. La paleta y las fuentes se definen como tokens en `@theme`. | `apps/web/src/styles/global.css` |
| [Literata](https://fonts.google.com/specimen/Literata) y [Public Sans](https://fonts.google.com/specimen/Public+Sans) | Tipografía de títulos (serif) y de texto (sans), desde Google Fonts. | `apps/web/src/layouts/Layout.astro` |
| [ASP.NET Core](https://learn.microsoft.com/aspnet/core) (.NET 10 LTS) | API / backend, en C#. | `apps/api/` |
| [Bun](https://bun.sh) | Gestor de paquetes y runtime. El lockfile es `bun.lock`. | `bun.lock` |

Es un monorepo: Bun administra los paquetes de JavaScript/TypeScript (workspaces) y `dotnet` administra la API con NuGet.

Requisitos: **Bun 1.4.5 o superior** y, para trabajar en la API, el **SDK de .NET 10**.

En Arch y derivados, el SDK no incluye lo necesario para compilar ASP.NET Core; hay que instalar también el targeting pack:

```sh
sudo pacman -S dotnet-sdk-10.0 aspnet-runtime-10.0 aspnet-targeting-pack-10.0
```

## 🔐 Inicio de sesión y roles

Por ahora el sitio no tiene inicio de sesión ni base de datos: se quitó Supabase para pasar a otra arquitectura. Las reglas de acceso, los roles y el modelo de datos que tiene que respetar el reemplazo están en [`docs/logica-actual.md`](docs/logica-actual.md).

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

Las reglas principales son:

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
│   │   │   ├── components/ # Piezas reutilizables: Header, Footer, Boton
│   │   │   ├── data/       # Planes, materias y equivalencias
│   │   │   ├── layouts/    # Layout.astro: estructura común de las páginas
│   │   │   ├── pages/      # Rutas: cada archivo es una página
│   │   │   └── styles/     # global.css: fuentes y paleta de colores
│   │   └── astro.config.mjs
│   └── api/                # API en ASP.NET Core
│       ├── Controllers/    # Endpoints
│       ├── DTOs/           # Formas de las respuestas
│       ├── Program.cs
│       └── Api.csproj
├── packages/
│   └── shared/             # Tipos TypeScript de las respuestas de la API
├── docs/
├── scripts/
│   └── check-agentes.mjs   # Verifica que AGENTS.md y CLAUDE.md sean iguales
├── AGENTS.md               # Reglas para agentes de IA
├── CLAUDE.md               # Reglas para Claude Code
├── global.json             # Versión del SDK de .NET
└── package.json            # Workspaces y scripts
```

## 🤝 Contribuir

- Los commits siguen [Conventional Commits](https://www.conventionalcommits.org/es/v1.0.0/) en español (ver `CLAUDE.md`).
- Usar siempre `bun`; no se versiona `pnpm-lock.yaml`, `package-lock.json` ni `yarn.lock`.

## 🙌 Créditos

- **[Berna](https://github.com/Bernard2806)**: constructor de ApunteUNLu. Impulsó una alternativa mejorada y actualizada para compartir apuntes y finales de la Licenciatura en Sistemas.
- **[Pri](https://github.com/PrisRedondo29)**: por el enorme trabajo de pensar y revisar todas las equivalencias entre los planes 17.13 y 17.14.
- **CODES** (Centro Organizado de Estudiantes de Sistemas · UNLu): desarrollo y mantenimiento de ApunteUNLu.

Los planes y equivalencias están documentados en [`docs/planes-y-equivalencias.md`](docs/planes-y-equivalencias.md).

## 📄 Licencia

Este proyecto está bajo la [Licencia MIT](LICENSE). Copyright © 2026 CODES (Centro Organizado de Estudiantes de Sistemas · UNLu).
