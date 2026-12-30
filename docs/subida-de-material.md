# Subida de material

Cómo entra un archivo al sitio, quién lo revisa y dónde se guarda. Se implementa en dos etapas: **la primera está hecha**; la segunda está diseñada, pero no programada.

## Circuito

1. **Subida** (`/subir`): el estudiante elige carrera, plan y materia, y sube un PDF, un Word, un PowerPoint, un LaTeX o las fotos de las hojas. Todo termina en un PDF. El título se completa solo con el nombre del archivo y lo puede cambiar; con fotos queda vacío. No decide nada más.
2. **Duplicado exacto:** si el SHA-256 coincide con el de un archivo existente, se le avisa y no se guarda. También se compara con el archivo ya limpio, por si alguien vuelve a subir algo que descargó del sitio.
3. **Limpieza:** el servidor arma un PDF nuevo sin datos ocultos. Si no puede, rechaza el archivo. **Nunca se guarda nada sin limpiar**, ni siquiera como pendiente.
4. **Pendiente:** solo lo ve quien puede revisarlo.
5. **Revisión** (`/revision`): la hacen los miembros de los centros a cargo de la carrera. Ven el título provisorio. Al aprobar lo confirman o lo cambian, y completan tipo, año y, si hace falta agrupar capítulos o temas, una carpeta opcional; al rechazar escriben el motivo. La decisión le llega a quien lo subió en `/notificaciones`.
6. **Publicación:** se ve en su materia y en las equivalentes, en los dos sentidos, sin copiar el archivo.
7. **Control:** la presidencia y la vicepresidencia de los centros a cargo de la carrera, y el rol `administrador`, ven en `/registro` quién aprobó o rechazó cada archivo, con buscador y filtros. Solo el `administrador` puede revertir. El material vuelve a pendiente y, si estaba publicado, deja de verse en el momento.

Quien revisa y quien lee no ven quién subió el material.

## Almacenamientos

| Dónde | Qué guarda |
| :--- | :--- |
| **Azure Blob Storage** | Lo pendiente, y lo rechazado durante 30 días |
| **Cloudflare R2** | Lo aprobado, sus miniaturas y la primera página de lo archivado |
| **Google Drive** (cuenta personal de quien mantiene el proyecto) | Lo archivado: lo aprobado que nadie abre hace 3 meses (90 días) |

- Los tres son privados. La API controla la sesión y el permiso, y lleva a un **enlace directo a R2 o a Azure Blob Storage que vence a los 5 minutos**. Así, leer y revisar no gasta la salida de datos de la API. Hasta que vence, quien tenga el enlace puede abrir ese archivo sin sesión.
- Para crear los enlaces, la cadena de conexión de Azure tiene que incluir la clave de la cuenta (`AccountKey`).
- Decidir solo cambia la base. `TareasMaterial` mueve los archivos en segundo plano, enseguida y cada 10 minutos, y reintenta lo que falla.
- Antes de borrar una copia comprueba que exista otra del mismo tamaño. La excepción es lo rechazado que cumplió 30 días: se borra, también su título, y queda solo el registro con el motivo.
- Cada archivo aprobado está **en un solo lugar: no hay respaldo**. Si R2 pierde datos, o se cierra o se llena la cuenta de Drive, esos archivos se pierden.

### Miniaturas

El listado de cada materia muestra una imagen chica de la primera página de cada archivo.

- **La crea el navegador de quien revisa**, con PDF.js, a partir del PDF ya limpio. Empieza al abrir el formulario de aprobar y se manda cuando se aprueba. La API no dibuja nada: comprueba que sea un JPEG de hasta 100 KB y 800 px, le quita los datos ocultos y la guarda en `miniaturas/`, en R2.
- Si falla, el material se publica igual y se ve un ícono. Después se puede crear desde **Ya revisados**, con **Crear la vista previa**. Lo mismo sirve para lo aprobado antes de que existieran.
- El listado trae un enlace directo a R2 para cada una, que vence en una hora. El navegador baja solo las que aparecen en la pantalla.
- Si se revierte la aprobación, se borra. Lo archivado la conserva.
- Crearla cuenta como abrir el archivo en el límite de aperturas de quien revisa.

**Hace falta configurar CORS**, porque para dibujar la página el navegador tiene que leer el PDF desde el código del sitio. Sin esto no hay miniaturas nuevas, pero todo lo demás funciona:

- **Azure**, en la cuenta de almacenamiento → *Uso compartido de recursos (CORS)* → *Blob service*: origen `https://apuntes.codesunlu.com.ar`, método `GET`, y 3600 de antigüedad máxima.
- **R2**, en el bucket → *Settings* → *CORS Policy*:

```json
[{ "AllowedOrigins": ["https://apuntes.codesunlu.com.ar"], "AllowedMethods": ["GET"] }]
```

### Visitas

El listado de cada materia muestra cuántas veces se abrió cada archivo.

- Suma `GET /api/material/{id}/archivo`, hasta **una visita por persona y por día**. No cuenta abrir lo pendiente, la primera página de lo archivado ni la lectura que hace el sitio para crear la miniatura.
- En la base queda solo el total (`Materiales.Visitas`), **nunca quién lo abrió**. Para no repetir, la API lo recuerda en memoria: si se reinicia o se duerme, puede volver a contar a la misma persona.
- Si se revierte la aprobación y se vuelve a aprobar, el total se conserva.

### Archivado

Lo hace la API sola (`TareasMaterial` y `AlmacenDrive`), sin que nadie tenga que mover archivos:

1. Si nadie abre un archivo durante 90 días, lo sube a la carpeta `Apuntes archivados` de Google Drive, comprueba con el SHA-256 que llegó igual y recién ahí lo borra de R2. En `muestras/`, en R2, queda un PDF con la primera página. El plazo se cuenta desde la última vez que se abrió o, si nunca se abrió, desde que se aprobó.
2. En la materia se sigue viendo, pero solo se abre la primera página. Quien quiera el resto toca **Pedir el archivo completo**.
3. La API lo trae de Drive, comprueba que sea el mismo, lo vuelve a publicar, borra la copia de Drive y le avisa en `/notificaciones` a quien lo pidió. Casi siempre tarda unos minutos. El plazo empieza de nuevo.
4. Si se revierte la aprobación, vuelve a los pendientes y también se borra de Drive.

No se archiva lo que tiene una sola página, porque la muestra sería el archivo entero, ni lo que pesa más de 25 MB.

- **Tope por día:** mover un archivo gasta la salida de datos de la API. Entre archivar y recuperar se mueven hasta 50 MB por día, y archivar solo usa 30 MB, para que quede lugar para los pedidos. Lo que no entra sigue al otro día.
- **Si algo falla**, el archivo se queda donde está y se reintenta al otro día. Para saber el motivo, el rol `administrador` puede usar **Probar Google Drive** en `/panel`: sube un archivo chico, lo lee y lo borra. Si dice `invalid_grant`, hay que volver a autorizar. No hay aviso automático.
- **Sin Drive configurado** no se archiva nada y todo queda en R2.
- **No mover a la papelera ni compartir con un enlace público** la carpeta de Drive: el material se lee solo con sesión en el sitio.

#### Autorizar Google Drive

Se hace una sola vez. El permiso es `drive.file`: la API solo ve los archivos que creó ella, no el resto de la cuenta.

1. En [Google Cloud](https://console.cloud.google.com/), en el mismo proyecto del ingreso con Google, activar la **Google Drive API**.
2. En *Google Auth Platform* → *Acceso a los datos*, agregar el permiso `https://www.googleapis.com/auth/drive.file`. En *Público*, comprobar que la aplicación esté **en producción**: si está en pruebas, el permiso vence a los 7 días.
3. En *Clientes*, crear uno de tipo **App de escritorio**.
4. En la terminal propia, nunca en el chat de una IA: `bun scripts/autorizar-drive.ts`. Pide el ID y el secreto, y muestra las tres variables para cargar en Azure.
5. En `/panel`, tocar **Probar Google Drive**.

Google anula el permiso si pasa 6 meses sin usarse, así que la API lo usa al arrancar y una vez por día. Se puede quitar en cualquier momento desde [la cuenta de Google](https://myaccount.google.com/connections). **No borrar ni cambiar el cliente**: con otro, la API puede dejar de ver lo ya archivado.

### Configuración

En desarrollo se usa la carpeta `apps/api/almacen-local` (`Almacenamiento:CarpetaLocal`), sin cuentas. En producción van como variables de entorno de Azure App Service:

| Variable | Valor |
| :--- | :--- |
| `Almacenamiento__Azure__ConnectionString` | Cadena de conexión de la cuenta |
| `Almacenamiento__Azure__Contenedor` | `pendientes` por defecto. Hay que crearlo, privado |
| `Almacenamiento__R2__Url` | `https://<cuenta>.r2.cloudflarestorage.com` |
| `Almacenamiento__R2__Bucket`, `__AccessKey`, `__SecretKey` | Del bucket de R2, sin acceso público |
| `Almacenamiento__Drive__ClientId`, `__ClientSecret`, `__RefreshToken` | Los que muestra `scripts/autorizar-drive.ts` |

Sin Azure o R2, el sitio funciona pero no deja subir. Sin Drive, no se archiva.

La API está en el plan gratuito de Azure App Service (F1), que tiene dos límites a tener en cuenta:

- **Se duerme sin uso**, porque no tiene Always On. La tarea corre dentro de la API, así que los plazos se cumplen recién cuando alguien entra al sitio.
- **165 MB de salida.** Abrir un PDF no los gasta, porque va directo desde el almacenamiento. Subirlo sí: la API lo copia una vez a Azure Blob Storage y, si se aprueba, otra a R2. Un archivo de 5 MB aprobado gasta unos 10 MB. Archivarlo o recuperarlo suma otros 5 MB cada vez.

## Subir una carpeta con Claude Code

Para quien revisa una carrera y tiene mucho material junto. La skill `/subir-apuntes <carpeta>` (`.claude/skills/subir-apuntes`) mira cada archivo, elige materia, tipo, título y carpeta, y **muestra una tabla. Recién con el OK** lo sube y lo aprueba. Lo que tiene datos personales o dudas queda pendiente en `/revision`.

- **No hay nada nuevo en la API:** `scripts/subir-apuntes.ts` usa los mismos pedidos que el sitio, así que valen la limpieza, los permisos y los límites de siempre. La decisión queda en `/registro` a nombre de quien dio el OK.
- **Sesión:** se guarda una vez con `bun scripts/subir-apuntes.ts sesion`, en la terminal propia y nunca en el chat. Copia la cookie del navegador en `~/.config/apuntes/sesion`. **Quien tenga ese archivo puede hacer todo lo que hace tu cuenta**: no compartirlo y borrarlo si no se usa más.
- **El OK vale para lo que se mostró:** la tabla da un código que deja de servir si cambia el lote o algún archivo.
- **Se puede cortar:** el avance queda en `apuntes-lote.json`, dentro de la carpeta. El mismo comando sigue desde ahí.
- **Salida de la API:** frena a los 100 MB por día, para dejarle lugar al sitio y a lo que se mueve a Drive. Cuenta solo lo que se subió desde esa computadora.
- **Privacidad:** el contenido de los archivos le llega al proveedor de la IA. Usarla solo con archivos propios, nunca con lo pendiente que subieron otras personas.
- Solo PDF y fotos. Necesita `poppler` (`pdfinfo`, `pdftotext` y `pdftoppm`).

Para probarla sin tocar el sitio: `APUNTES_URL=http://localhost:5119` y `APUNTES_CONFIG` con otra carpeta para la sesión.

## Datos ocultos

El sitio promete borrarlos, así que esto no se puede debilitar. Se hace en `LimpiadorArchivos`, antes de guardar:

- **Fotos:** se vuelven a dibujar desde cero. No queda nada del archivo original.
- **PDF, y todo lo que se convierte a PDF:** se pasan las páginas a un documento nuevo. Se quitan autor, título, programa, XMP, adjuntos, código, miniaturas, coordenadas, rutas que anota pdfTeX, enlaces a archivos locales, notas ocultas y el nombre y la fecha de los comentarios. También los datos de las fotos que tenga adentro.
- **Fecha:** queda el día en que se subió, sin la hora.
- **Control final:** el servidor vuelve a abrir el resultado y, si encuentra algo de eso, rechaza el archivo.
- **Word:** los comentarios se quitan antes de convertir, porque el conversor los escribe en la página con el nombre de quien los hizo.

Lo que está **escrito en la página** no es un dato oculto y no se borra: un nombre en la carátula, un encabezado o el `\author` de LaTeX. Eso lo tiene que ver quien revisa.

Lo prueban `bun run test` y `bun run test:api`, que también corren en cada pull request. Si se agrega un formato o se actualiza un conversor, probar con archivos que tengan autor, comentarios, fotos con ubicación y rutas locales.

## Nombre del archivo

- El nombre original **no se manda a la API**: puede tener datos personales. Solo va el título, que quien sube ve y puede corregir antes.
- Se guarda con un identificador. Al descargarlo se llama como su título (`Almacenes.Disposicion`), o `apuntes.pdf` si no tiene.

## Límites

25 MB por envío, 40 fotos, 300 páginas y 20 archivos sin revisar por persona.

### Para no pasarse de lo gratuito en R2

R2 regala por mes 10 GB, 1 millón de escrituras y 10 millones de lecturas, y **cobra lo que se pase**. Cloudflare no permite poner un tope de gasto para R2, solo una alerta por mail, así que el freno lo pone la API:

- **Espacio:** con 9,5 GB ocupados no se puede aprobar ni volver a subir nada (`TareasMaterial.TopePublicados`). Lo que falta revisar queda pendiente y lo publicado se sigue viendo. Se mide lo que hay de verdad en el bucket, así que **no guardar ahí otras cosas**, y los otros buckets de la cuenta no se cuentan, pero gastan la misma cuota.
- **Lecturas:** cada persona puede abrir 100 archivos por hora y ver 300 listados, que gastan una lectura por miniatura (`LimiteAperturas`). No es un tope exacto: un enlace ya entregado se puede leer varias veces hasta que vence.

Precios si se pasa la cuota, según el aviso de Cloudflare de diciembre de 2026:

| Qué | Precio |
| :--- | :--- |
| Espacio | USD 0,015 por GB al mes. **Sube a USD 0,0185**: el 1 de enero de 2027 para suscripciones nuevas y el 15 de marzo de 2027 para las que ya existían |
| Escrituras (clase A) | USD 4,50 por millón |
| Lecturas (clase B) | USD 0,36 por millón |
| Descarga de datos | Gratis |

## Word y PowerPoint

- Se convierten **en el navegador** de quien sube, con `reamkit` (MIT) en un worker. La API solo recibe el PDF y lo limpia como a cualquier otro. No hace falta LibreOffice en el servidor.
- Quien sube puede abrir el PDF antes de enviarlo.
- Las tipografías se bajan de jsDelivr. Si falta una y se perdería texto, como los símbolos matemáticos, **no se convierte** y se pide un PDF.
- Solo `.docx` y `.pptx`. Los `.doc` y `.ppt` viejos perdían tablas y numeraciones en las pruebas, así que se pide guardarlos en un formato nuevo.
- La versión de `reamkit` está fija porque es un proyecto joven. Antes de actualizarla, comparar el resultado con apuntes reales que tengan fórmulas, tablas y gráficos.

## LaTeX

- Se acepta un `.tex` solo o con sus archivos, o el `.zip` del proyecto, como lo descarga Overleaf. El documento principal es el que tiene `\documentclass`; si hay varios, el de la carpeta más alta y, entre esos, `main.tex`.
- Compila **en el navegador** con `glyphtex-engine` (MIT, es Tectonic/XeTeX). El motor y los paquetes son unos 30 MB que se sirven desde el propio sitio y se bajan solo si alguien elige un LaTeX.
- El motor no trae el español de `babel`: está en `apps/web/src/tex`.
- Antes de compilar se quitan `[T1]{fontenc}`, `lmodern` e `inputenc`, que lo hacen fallar y no le hacen falta. Lo que no está en UTF-8 se convierte.
- No funcionan `minted`, `biber`, `times`, `helvet` ni los paquetes que el motor no trae. Se muestra el error y se pide el PDF. Tampoco separa en sílabas en español.
- `\today` toma la fecha de la conversión, así que el mismo proyecto subido otro día no se detecta como duplicado exacto.

## Segunda etapa

- **OCR sin servidor aparte:** en el navegador de quien sube o con un paquete NuGet. Si corre en el navegador, el texto se puede falsear: sirve para sugerir parecidos, no para decidir.
- **Huellas por página:** del texto, o hash perceptual si es pura imagen.
- **Parecidos:** se buscan en la materia y sus equivalentes, y se marcan al revisar.
- **Versiones:** aprobar como versión de otro material.
- **Páginas compartidas:** cada página se guarda una sola vez y el material es una lista ordenada de páginas. Al borrar un rechazado, se borran solo las que nadie más usa.

## Licencias

PDFsharp queda fijo en la 6.2.4, que es MIT. Desde la 6.5 es AGPL o comercial, y este proyecto es MIT.
