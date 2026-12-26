# Lógica de la etapa con Supabase

Qué hacía ApunteUNLu y con qué reglas antes de quitar Supabase para pasar a otra arquitectura. Sirve para reconstruir el mismo comportamiento con otras herramientas.

- **Fecha:** 25/12/2026.
- **Último commit de referencia:** `b4b1059`. Todo el código y el SQL que se mencionan acá se pueden recuperar desde ahí, por ejemplo con `git show b4b1059:src/lib/sesion.ts`.
- **Situación:** Supabase ya se quitó del repo, junto con el inicio de sesión, los roles y `supabase/`. Lo que sigue describe el estado en ese commit; `apps/web/src/data/` se conserva.
- **Alcance:** describe lo que dice el repo. No se comparó con la base real, así que no hay constancia de que todas las migraciones estén aplicadas.

## Estado al quitar Supabase

| Parte | Estado |
| :--- | :--- |
| Inicio de sesión con Google | Hecho |
| Roles `estudiante` y `administrador` | Hecho |
| Catálogo de carreras, planes, materias y equivalencias | Esquema y carga escritos en migraciones. El sitio todavía no lo consulta |
| Formulario para subir material (`/subir`) | Pendiente: sólo están los textos que explican el circuito |
| Listado de material (`/material`) | Pendiente |
| Moderación (`/panel`) | Pendiente: sólo hay tarjetas informativas |
| Tabla de material y almacenamiento de archivos | Sin empezar |

## Reglas del producto

> [!NOTE]
> Cambio posterior a este documento (25/12/2026): el sitio abarca **todas las carreras** y cada una la administra su centro de estudiantes, si elige participar. El reemplazo necesita que el rol de administrador sea **por carrera**, no global.

Son independientes de la tecnología.

### Acceso

- El inicio y sus secciones son públicos.
- Para ver y subir material hace falta iniciar sesión, únicamente con Google.
- El panel es sólo para administradores.

### Roles

- Toda cuenta nueva entra como `estudiante`, de forma automática.
- `administrador` se asigna a mano. Nadie puede cambiar su propio rol desde el sitio.
- Cada usuario puede leer su propio rol, no el de los demás.

### Circuito de un aporte

1. El estudiante elige el tipo (apunte o resumen, parcial, final) y la materia.
2. Un administrador lo revisa. **Nada se publica directamente.**
3. Si tiene datos personales o algo que identifique a alguien, se rechaza o pasa a censura antes de publicarse.
4. El servidor borra los datos ocultos del archivo (autor de un PDF o Word, ubicación de una foto). Si no puede, no se publica.
5. Una vez aprobado, aparece en el material de la materia.

### Antigüedad del material

| Categoría | Rango | Qué se hace |
| :--- | :--- | :--- |
| Reciente | Hasta 3 años | Se publica y aparece primero |
| De referencia | De 3 a 5 años | Se publica después del reciente |
| Años anteriores | Más de 5 años | Se publica sólo si tiene un valor especial. Si no, se guarda en un archivo aparte |

Los nombres son neutros a propósito: describen el momento del material, no su valor. Estas reglas hoy son sólo texto en `apps/web/src/pages/subir.astro`; ningún código las aplica.

## Control de sesión en el sitio

El sitio es estático y todo el control ocurre en el navegador.

| Archivo | Responsabilidad |
| :--- | :--- |
| `src/lib/supabase.ts` | Crea el cliente. Falla si faltan las variables de entorno |
| `src/lib/sesion.ts` | Protege enlaces y páginas, y maneja el modal |
| `src/lib/roles.ts` | `obtenerRol()`: devuelve el rol, o `null` si no hay sesión o falla la lectura |
| `src/layouts/Layout.astro` | Recibe `requiereSesion` y `rolRequerido`, y los pasa al `<body>` como atributos `data-` |
| `src/components/ModalSesion.astro` | Modal con el botón "Continuar con Google" |
| `src/components/Header.astro` | Muestra el botón "Panel" si el rol es `administrador` |

Comportamiento:

- **Enlace protegido** (`data-requiere-sesion`): con sesión, navega. Sin sesión, abre el modal y recuerda el destino para volver ahí después de entrar.
- **Página protegida** (`data-protegida`): el `<main>` arranca oculto y se muestra al confirmar la sesión. Sin sesión, abre el modal.
- **Cerrar el modal** sin iniciar sesión en una página protegida lleva al inicio.
- **Página con rol** (`data-rol-requerido`): si la cuenta no tiene el rol, redirige al inicio.
- **Error al iniciar sesión:** se muestra "No pudimos iniciar sesión. Probá de nuevo." y se vuelve a habilitar el botón.
- Todavía no hay forma de cerrar sesión desde la interfaz.

> [!IMPORTANT]
> Ocultar el `<main>` no es seguridad: el HTML de las páginas protegidas se puede descargar igual. Los datos los protegía RLS en la base. La nueva arquitectura tiene que validar sesión y rol **del lado del servidor** antes de entregar material o aceptar cambios.

## Modelo de datos

Los tipos son los de Postgres. El SQL completo está en `supabase/migrations/`.

| Tabla | Columnas | Reglas |
| :--- | :--- | :--- |
| `perfiles` | `id`, `rol`, `creado_at` | `id` es el de la cuenta y se borra con ella. `rol` sólo admite `estudiante` (por defecto) o `administrador` |
| `carreras` | `id`, `nombre` | |
| `planes_estudio` | `id`, `carrera_id`, `identificador`, `nombre` | Un plan pertenece a una carrera |
| `materias` | `id`, `identificador`, `nombre` | |
| `planes_materias` | `plan_id`, `materia_id`, `cuatrimestre` | Clave compuesta por plan y materia. `cuatrimestre` va de 1 a 11; 11 es el final de carrera |
| `materias_equivalentes` | `materia_destino_id`, `materia_origen_id` | Clave compuesta por ambas. No pueden ser la misma materia |

Decisiones de diseño:

- **El código oficial (`identificador`) no es clave.** Cada tabla tiene un `id` propio, porque el código puede repetirse.
- **Una materia puede estar en varios planes.** Por ejemplo, 41407, 11410, 11083 y 11091 están en el 17.13 y en el 17.14, y se guardan una sola vez.
- **Las equivalencias son direccionales:** el destino es del 17.14 y el origen del 17.13. Si un destino tiene varios orígenes, se requieren todos juntos.
- **Las optativas del catálogo** son materias sin plan.

### Permisos

| Quién | `perfiles` | Catálogo |
| :--- | :--- | :--- |
| Sin sesión | Nada | Nada |
| Estudiante | Lee su fila | Lee todo |
| Administrador | Lee su fila | Lee y escribe todo |

Se aplicaban con RLS y la función `es_administrador()`. Un trigger (`al_crear_usuario`) creaba el perfil de cada cuenta nueva.

### Datos cargados

1 carrera, 2 planes, 88 materias (81 en planes y 7 optativas), 85 vínculos entre plan y materia (43 del 17.14 y 42 del 17.13) y 37 equivalencias.

> [!NOTE]
> Cambio posterior a este documento (26/12/2026): los planes, las materias y las equivalencias volvieron a la base y se cargan con un JSON desde el panel. Los JSON de `apps/web/src/data/` se quitaron. Ver [`planes-y-equivalencias.md`](planes-y-equivalencias.md).

La fuente de verdad son los JSON de `apps/web/src/data/`, **que no dependen de Supabase y hay que conservar**. Tienen además datos que nunca se pasaron a la base: correlativas, carga horaria, año y notas. Las reglas de lectura y las cuatro equivalencias que estaban rotas están en [`planes-y-equivalencias.md`](planes-y-equivalencias.md).

## Descartado: verificación por legajo

Se probó validar a los estudiantes por legajo contra el padrón electoral, primero asociado a la cuenta de Google y después sin contraseña. Se eliminó y se volvió a usar sólo Google. La versión sin contraseña sólo comprobaba que el legajo figurara en el padrón, no que fuera de quien lo escribía.

## Qué cambió al quitar Supabase

- Se eliminaron `src/lib/`, `ModalSesion.astro`, `supabase/`, `.env.example`, las variables `PUBLIC_SUPABASE_*` y el paquete `@supabase/supabase-js`.
- `/material` y `/subir` quedaron públicas: sólo tienen textos informativos.
- `/panel` sigue existiendo, sin enlaces desde el sitio y sin control de rol. Hay que protegerla antes de sumarle funciones.

El deploy automático a Netlify (`.github/workflows/deploy.yml` y `netlify-cli`) también se quitó: hoy no hay ningún deploy configurado.

Los secretos `PUBLIC_SUPABASE_*` de GitHub también se eliminaron. Fuera del repo pueden quedar el proyecto de Supabase y las credenciales de Google OAuth.

## Qué tiene que resolver la nueva arquitectura

- Inicio de sesión con Google y sesión persistente.
- Roles, con control del lado del servidor.
- Dónde vive el catálogo: en una base o directamente en los JSON.
- Material: tipo, materia, autor, fecha, estado de revisión y categoría de antigüedad.
- Borrado de metadatos de cada archivo antes de publicarlo: el sitio se lo promete a quien sube.
- Almacenamiento de archivos, sin acceso público a lo que todavía no se aprobó.
