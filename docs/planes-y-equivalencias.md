# Planes de estudio y equivalencias

Guía para quien cargue o consulte los planes de una carrera. Hoy la única con planes es la Licenciatura en Sistemas: el **17.14** (vigente) y el **17.13** (anterior, que todavía se cursa).

## Dónde está cada cosa

| Qué | Dónde | Notas |
| :--- | :--- | :--- |
| Planes, materias y equivalencias | Tablas `PlanesEstudio` y `MateriasPlanes` | Es lo que muestra el sitio. |
| JSON de cada plan de Sistemas | [`planes/`](planes/) | Copia de la carga inicial. Editarla no cambia el sitio: hay que cargarla desde el panel. |
| Instrucciones para la IA | [`prompt-plan.md`](prompt-plan.md) | Convierten la página de la UNLu en el JSON. El panel muestra este mismo archivo. |
| Optativas de Sistemas | [`planes/sistemas-optativas.json`](planes/sistemas-optativas.json) | Oferta complementaria, sin plan. El sitio todavía no la usa. |

Las fuentes oficiales son las páginas de la UNLu: [plan 17.14](https://www.unlu.edu.ar/carg-sistemas.html) y [plan 17.13](https://www.unlu.edu.ar/carg-sistemas-1713.html). Si los datos y la web difieren, manda la web. Se compararon el 26/12/2026.

## Cargar o corregir un plan

Lo hace el rol `administrador`, desde **Planes de estudio** en `/panel`.

1. Copiar las instrucciones del panel en un asistente de IA y pegar al final el contenido de la página del plan.
2. Revisar el JSON contra la página: la IA puede equivocarse.
3. Guardarlo en un archivo `.json`, elegir la carrera y cargarlo.

- Si la carrera ya tiene un plan con ese número, **se reemplaza entero**. Para corregir uno, descargarlo desde el panel, editarlo y volver a cargarlo.
- Hay un solo plan vigente por carrera: al cargar uno como vigente, el otro deja de serlo.
- Primero va el plan anterior y después el nuevo, porque las equivalencias se controlan contra el anterior.
- La API rechaza el archivo entero si algo no cierra (códigos repetidos, correlativas que no existen, campos desconocidos) y explica qué corregir.

## Formato del JSON

Los campos están explicados en [`prompt-plan.md`](prompt-plan.md). Hay dos más, que no salen de la página y se completan a mano:

- `equivalencias`: códigos del **plan anterior** (`planAnterior`). Si falta, se conservan las que ya tenía esa materia; con `[]` se borran.
- `aclaracionEquivalencias`: texto para lo que una lista de códigos no puede decir, como alternativas de planes más viejos. Si falta, se conserva la que ya tenía; con `""` se borra.

El campo `icono` lo elige la IA y se ve en la tarjeta de la materia:

- Es el nombre de un ícono de [Lucide](https://lucide.dev/icons), como `database`. Si falta, se conserva el que ya tenía esa materia; si no tenía, se ve un libro.
- El panel controla que exista en la versión de Lucide del sitio y, si no, no carga el plan. La API solo controla el formato.
- El sitio publica cada ícono en `/iconos/<nombre>.svg`. Al actualizar `@lucide/astro`, revisar que no se haya renombrado ninguno de los que están en uso.

## Reglas de las equivalencias

- Van **solo del plan anterior al nuevo**, nunca al revés: lo aprobado en el 17.13 vale en el 17.14. Se guardan en la materia del plan nuevo.
- Si una materia tiene varias, **todas se requieren juntas** (ej.: 13021 requiere 11072 y 11073).
- Una materia con el mismo código en los dos planes es la misma, y no hace falta cargarle una equivalencia.
- El material sí puede servir en los dos sentidos, por eso el sitio enlaza las materias en ambas páginas.

## Códigos internos

Las materias sin código oficial usan uno propio, con `codigoInterno: true` para que no se vea en el sitio:

- Plan 17.13: `OP1`, `OP2`, `OP3` (Optativas I, II y III).
- Plan 17.14: `AO-1714` (Actividades Optativas).

## Fuente de las equivalencias de Sistemas

Salen del **Anexo VI de la Resolución HCS N° 260/24**, rectificado por la [Resolución HCS N° 836/24](https://www.planesdeestudio.unlu.edu.ar/sites/www.planesdeestudio.unlu.edu.ar/files/site/17-SCAN/RES%20HCS%20836-24.pdf). Se compararon con la tabla el 26/12/2026.

- **14031** (Teoría de la Computación): el anexo la nombra 11419 por error; la 836/24 lo corrige.
- **21279** ← 21420 (Taller de Emprendimientos Tecnológicos), que no está entre las materias del 17.13. Va como aclaración.
- **14034** y **11289**: además de la materia del 17.13, admiten otra como alternativa (11408 y 10043), no las dos juntas. Van como aclaración porque no están en el 17.13.
- **Actividades Optativas**: no tienen equivalencia automática con las optativas del 17.13; las evalúa la Coordinación de la Carrera.
- **14029** (Administración de Redes): no figura en la tabla. El relevamiento original la vinculaba con la 11085; queda como sugerencia de material.
- **11294** (Tesina de Grado): no figura en la tabla y no tiene equivalencia.

## Créditos

El relevamiento de las equivalencias entre los planes 17.13 y 17.14 lo hizo [Pri](https://github.com/PrisRedondo29). Ver también la sección de créditos del README principal.
