# 04 · El contrato de la API

El contrato es `openapi.yaml` (OpenAPI 3.1), escrito a mano. Vive en `web/api/openapi.yaml` y
es la fuente de verdad del mock de la Etapa A y del back de la Etapa B (ADR 0010). La
versión de este directorio es la inicial: W1 la copia al repo sin cambios.

Validado el 2026-11-30 con Redocly CLI: sin errores. Quedan 10 avisos, todos por lecturas
que no declaran una respuesta 4xx propia (usan `default`); es intencional.

## 1. Operaciones

| Operación | Método y ruta | Usa la pantalla | Fuente real (Etapa B) |
| --- | --- | --- | --- |
| `getLaunch` | `GET /api/launch` | Todo el sitio (fase), portada, barra de aviso | Configuración |
| `getSiteSettings` | `GET /api/site` | Encabezado, pie, barras, registro | Configuración |
| `getServerStatus` | `GET /api/server/status` | Portada (modo en línea) | API Website de OpenMU, `status` |
| `getServerFacts` | `GET /api/server/facts` | Portada | Configuración + estado |
| `getServerInfo` | `GET /api/server/info` | Información | Configuración |
| `listEvents` | `GET /api/events` | Información `#eventos` | API Website de OpenMU, `events` + horarios |
| `getNextEvent` | `GET /api/events/next` | Portada (modo en línea) | Ídem |
| `listNews` | `GET /api/news` | Portada, Noticias | `web/content/noticias/` |
| `getNewsArticle` | `GET /api/news/{slug}` | Nota | Ídem |
| `getContentPage` | `GET /api/pages/{slug}` | Información `#sistema`, Legal | `web/content/paginas/` |
| `listFaq` | `GET /api/faq` | Portada, Información, Descargas | `web/content/faq.yaml` |
| `listCharacterRanking` | `GET /api/ranking/characters` | Portada, Ranking | Vistas SQL de solo lectura |
| `getCharacterRank` | `GET /api/ranking/characters/{name}` | Ranking (buscar) | Ídem |
| `listGuildRanking` | `GET /api/ranking/guilds` | Portada, Ranking | Ídem |
| `listPkRanking` | `GET /api/ranking/pk` | Ranking | Ídem |
| `getDownloads` | `GET /api/downloads` | Descargas | Configuración |
| `getClientManifest` | `GET /api/client/manifest` | El launcher (D9), no la web | Configuración |
| `createAccount` | `POST /api/accounts` | Crear cuenta | API Website de OpenMU, `accounts` |

Diferencias con `secciones.md`, todas a propósito:

- Se agrega `GET /api/site`: los enlaces de comunidad, el aviso y los flags tenían que salir
  «de la config» y no tenían operación.
- Se agregan `GET /api/pages/{slug}` y `GET /api/faq` para el contenido en Markdown.
- Se agrega `GET /api/ranking/characters/{name}` para «buscar por nombre y saltar al puesto».
- La wiki **no** tiene operaciones: `wiki-data.json` es un archivo estático versionado.
- No hay operación para el `.ics` de «Agregar al calendario»: lo arma el front con los datos
  de `getLaunch` (una función pura en `shared/util`).

## 2. Convenciones

| Tema | Regla |
| --- | --- |
| Nombres | Rutas en inglés, en minúsculas y con guiones. Propiedades en `camelCase`. Valores de enumeración en minúsculas con guiones |
| `operationId` | Verbo + sustantivo en `camelCase`: `list…` para colecciones, `get…` para un recurso, `create…` para altas. De ahí salen los nombres del cliente generado |
| Nulos | Los campos opcionales son **obligatorios y anulables** (`type: [string, 'null']`), no ausentes. El cliente nunca distingue «falta» de «es nulo» |
| Fechas | `date-time` en UTC. Los horarios de eventos (`timesOfDay`) son `HH:mm` en la zona `timeZone` |
| Textos | Los textos visibles que manda la API (títulos, etiquetas, mensajes de error) están en español |
| Tamaños | En bytes, `int64`. El front los formatea |
| Dinero | Entero sin decimales más `currency` |
| Enlaces | `Link.href` es una ruta interna que empieza con `/` o una URL `https://`. Nunca `http:`, `javascript:` ni `data:` |
| Objetos de pedido | `additionalProperties: false` en los cuerpos de entrada |

## 3. Paginación

Parámetros `page` (desde 1) y `size`. La respuesta lleva los datos de página al mismo nivel
que `items`:

```json
{ "page": 1, "size": 50, "totalItems": 240, "totalPages": 5, "items": [] }
```

- Los rankings agregan `updatedAt`, la hora en que se calculó lo que está en caché. De ahí
  sale el «Actualizado hace N min».
- Una página más allá de la última devuelve `items: []` con los totales correctos, no un
  error.
- `size` fuera de rango es un 400 de validación.
- «Cargar más» en Noticias pide la página siguiente y concatena; no hay cursores porque el
  contenido no cambia mientras se lee.

## 4. Errores

Todos los errores son `application/problem+json` (RFC 9457) con el esquema `ProblemDetail`:

```json
{
  "type": "https://mudynasty.example/problems/login-name-taken",
  "title": "Ese usuario ya existe",
  "status": 409,
  "code": "login-name-taken",
  "detail": "Elegí otro nombre de usuario.",
  "instance": "/api/accounts",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

- `code` es lo que el front usa para decidir. `title` y `detail` son texto para personas.
- `traceId` es el identificador de traza de OpenTelemetry; se muestra en el estado de error
  como «Código de soporte».
- `type` usa el dominio definitivo cuando exista (D6). Mientras tanto,
  `https://mudynasty.example/problems/<code>`.
- Nunca viajan trazas de pila, nombres de clases, SQL ni mensajes de servicios internos.

| `code` | Estado | Cuándo | Qué hace el front |
| --- | --- | --- | --- |
| `validation` | 400 | Parámetro o cuerpo inválido. Trae `errors[]` por campo | Marca los campos |
| `not-found` | 404 | No existe el recurso | Página 404 o estado vacío |
| `login-name-taken` | 409 | Usuario existente. Trae `suggestions[]` | Error en el campo con sugerencias |
| `password-compromised` | 422 | La contraseña aparece en filtraciones | Error en el campo contraseña |
| `turnstile-failed` | 422 | Turnstile no validó | Reinicia el desafío y avisa |
| `rate-limited` | 429 | Demasiados pedidos. Trae `Retry-After` | Avisa y deshabilita el botón ese tiempo |
| `registration-disabled` | 503 | Función apagada | Pantalla «muy pronto» |
| `game-server-unavailable` | 503 | El servidor de juego no respondió | «Probá en unos minutos; no se perdió nada» |
| `unavailable` | 503 | Otra dependencia caída | Estado de error con reintento |
| `unexpected` | 500 | Cualquier otra cosa | Estado de error con reintento |

Sobre la enumeración de cuentas: el nombre de usuario tiene que ser único, así que el
registro revela si un nombre existe. Es inevitable y se acota con Turnstile y con el límite
de pedidos. El **email no se verifica como único**: la API del juego no lo exige y la web no
manda correos, así que no hay forma segura de decir «ese email ya está usado». El estado
«email ya usado» de `secciones.md` se quitó (ver el informe).

## 5. Caché

El back pone `Cache-Control` en cada respuesta. El mock pone los mismos valores, para que el
comportamiento del navegador sea el mismo en las dos etapas.

| Operación | `Cache-Control` | Caché interna del back |
| --- | --- | --- |
| `getLaunch` | `no-store` | No |
| `getServerStatus` | `public, max-age=10` | 15 s |
| `getSiteSettings`, `getServerFacts` | `public, max-age=60, stale-while-revalidate=300` | 60 s |
| `getServerInfo`, `getDownloads` | `public, max-age=300, stale-while-revalidate=600` | 5 min |
| `listEvents`, `getNextEvent` | `public, max-age=30` | 60 s |
| `listNews`, `getNewsArticle`, `getContentPage`, `listFaq` | `public, max-age=300, stale-while-revalidate=3600` | Hasta que cambie el contenido |
| Rankings | `public, max-age=60` | 5 min |
| `getClientManifest` | `public, max-age=60` + `ETag` | 60 s |
| `createAccount` | `no-store` | No |
| Errores | `no-store` | No |

## 6. HTML dentro del contrato

Los campos `bodyHtml`, `answerHtml` y `legalNoticeHtml` llevan HTML que el servidor generó
desde Markdown y saneó con una lista de permitidos. El front lo muestra con `mu-rich-text`,
que usa el saneador de Angular (compatible con Trusted Types). Hay dos barreras y ninguna
confía en la otra.

Etiquetas permitidas: `p`, `br`, `h2`, `h3`, `h4`, `ul`, `ol`, `li`, `strong`, `em`,
`a`, `blockquote`, `code`, `pre`, `table`, `thead`, `tbody`, `tr`, `th`, `td`, `img`,
`figure`, `figcaption`, `hr`, `aside`.

Atributos permitidos: `href` y `title` en `a`; `src`, `alt`, `width`, `height` y `loading`
en `img`; `id` en los títulos; `scope` en `th`; `class` solo con los valores `note`,
`warning` y `tip` en `aside`.

Reglas:

- `href` y `src` solo con rutas internas (`/…`) o `https://`.
- Los enlaces externos salen con `rel="noopener noreferrer"` y `target="_blank"`.
- Enlace a un item de la wiki: en el Markdown se escribe `[[item:8-1]]` o
  `[[item:8-1|Dragon Armor]]` y el servidor lo convierte en
  `<a href="/wiki/items/dragon-armor-8-1">Dragon Armor</a>`.
- Avisos: un bloque `> [!NOTE]`, `> [!WARNING]` o `> [!TIP]` se convierte en
  `<aside class="note">`.
- Los títulos reciben un `id` derivado del texto; de ahí sale `toc`.

El mock (`marked`) y el back (`commonmark-java` + OWASP Java HTML Sanitizer) tienen que
producir lo mismo para los archivos de `web/content/`. En la Etapa B, una prueba compara la
salida del back con las instantáneas que dejó el mock.

## 7. Cómo se cambia el contrato

1. Se edita `web/api/openapi.yaml` y, si hace falta, sus ejemplos.
2. `npm run api:lint` (Spectral) tiene que pasar.
3. `npm run api:generate` regenera cliente, esquemas y mocks. Lo generado no se versiona.
4. `mocks/contract.spec.ts` valida que cada handler respete el contrato nuevo.
5. En la Etapa B, la prueba de contrato del back compara el OpenAPI que produce springdoc
   con este archivo, usando `oasdiff`: cualquier diferencia en rutas, parámetros, esquemas o
   códigos de estado rompe el build. Las descripciones y los ejemplos no se comparan.
6. En cada PR, `oasdiff breaking` contra la rama de integración marca los cambios
   incompatibles. Uno incompatible exige un ADR y, después de la apertura, una ruta `/api/v2`.

Un cambio de contrato lo propone el worker en su informe y lo aprueba el orquestador: como
todas las unidades dependen del mismo archivo, se integra antes que el resto de la unidad.

## 8. Reglas de Spectral (`.spectral.yaml`)

Se extiende `spectral:oas` y se agregan estas reglas propias, todas con severidad `error`:

| Regla | Qué exige |
| --- | --- |
| `mu-operation-id-camel` | `operationId` en `camelCase` y con prefijo `get`, `list` o `create` |
| `mu-paths-kebab` | Segmentos de ruta en minúsculas con guiones |
| `mu-properties-camel` | Propiedades en `camelCase` |
| `mu-response-example` | Toda respuesta 2xx con cuerpo tiene `example` |
| `mu-problem-json` | Toda respuesta 4xx o 5xx usa `application/problem+json` |
| `mu-no-inline-enum-dup` | Una enumeración que aparece en dos lugares va a `components/schemas` |
| `mu-required-nullable` | No hay propiedades opcionales en respuestas: son obligatorias y, si corresponde, anulables |
| `mu-cache-header` | Toda respuesta 200 de un `GET` declara `Cache-Control` |
