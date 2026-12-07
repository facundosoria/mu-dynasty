# 06 · Seguridad

La seguridad no es una fase: cada unidad implementa los controles que le tocan y la CI los
hace cumplir. El objetivo medible es **OWASP ASVS 5.0 nivel 2** en todo lo que aplica (§16).

Este documento es la fuente de `web/docs/security/threat-model.md` (§1 a §3) y de
`web/docs/security/asvs.md` (§16). W1c los copia al repo y desde ahí se mantienen.

---

## 1. Qué se protege y de quién

### 1.1 Activos

| # | Activo | Dónde vive | Qué pasa si se pierde |
| --- | --- | --- | --- |
| A1 | Cuentas del juego (usuario, hash, email, personajes, items) | PostgreSQL de OpenMU | Robo de cuentas e items; fin de la confianza en el servidor |
| A2 | API key Website de OpenMU | Secreto del back | Altas masivas de cuentas, lectura de estado y eventos |
| A3 | Credencial `web_readonly` | Secreto del back | Lectura de las tres vistas (datos que ya son públicos) |
| A4 | Credencial `web_owner` | Solo en el paso de migración | Lectura de personajes, cuentas y guilds; alterar las vistas |
| A5 | Token de operador de MuControl y la red interna | Fuera de la web | Control total del juego. **La web no lo tiene** |
| A6 | Contraseña en tránsito durante el registro | Memoria del navegador, del back y de OpenMU | Robo de la cuenta recién creada |
| A7 | Integridad del sitio (HTML, JS, contenido) | Imágenes y `web/content` | Phishing a los jugadores desde el dominio oficial |
| A8 | Integridad de las descargas (enlace, SHA-256, manifiesto) | Configuración del back | Malware distribuido como «el cliente» |
| A9 | Disponibilidad del sitio y del juego | Todo | El día de la apertura no se puede entrar |
| A10 | La cadena de build (repo, CI, imágenes) | GitHub, registro de imágenes | Todo lo anterior a la vez |

### 1.2 Actores

| Actor | Qué quiere | Capacidad |
| --- | --- | --- |
| Bot de registro | Crear cuentas en masa (granjas, reservar nombres) | Miles de pedidos, IP rotativas |
| Ladrón de cuentas | Entrar a cuentas ajenas | Listas de credenciales filtradas, phishing |
| Competidor o jugador enojado | Tirar el sitio o el juego el día de la apertura | Tráfico, abuso de endpoints caros |
| Scraper | Copiar ranking y wiki | Lecturas masivas |
| Atacante de la cadena de suministro | Meter código en una dependencia o en una Action | Paquete comprometido, typosquatting |
| Colaborador descuidado | Nadie; es un accidente | Subir un secreto, publicar un puerto interno |

Fuera de alcance: un atacante con acceso al host o a la base como administrador, y los
ataques al cliente del juego o a su protocolo (son del proyecto del juego).

### 1.3 Límites de confianza

```mermaid
flowchart LR
  subgraph Internet
    N[Navegador]
    L[Launcher]
  end
  subgraph Publica[Red publica de Docker]
    NG[nginx]
  end
  subgraph Interna[Red interna de Docker]
    SSR[SSR Node]
    BE[Back Spring]
  end
  subgraph Juego[Red del juego]
    OM[OpenMU: API Website]
    MC[MuControl]
    PG[(PostgreSQL)]
  end
  N -- HTTPS --> NG
  L -- HTTPS --> NG
  NG --> SSR
  NG -- /api --> BE
  SSR -- /api --> BE
  BE -- X-Api-Key --> OM
  BE -. opcional, solo lectura .-> MC
  BE -- web_readonly --> PG
  BE -- HTTPS saliente --> T[Turnstile, HIBP]
```

Solo nginx tiene un puerto publicado. Cada flecha que cruza un recuadro es un límite de
confianza y tiene controles en la tabla de su flujo.

---

## 2. Modelo de amenazas: STRIDE por flujo

Columnas: la amenaza, el control y dónde se comprueba que el control existe. «Unidad» es la
que lo implementa.

### 2.1 Visita anónima con SSR

Navegador → nginx → SSR de Angular → HTML con datos de la API.

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Sitio falso o intermediario que modifica la página | TLS 1.2+, HSTS con `preload`, sin recursos de terceros | SSL Labs y securityheaders en F8 | F8 |
| T | XSS: script inyectado en la página | CSP con nonce y `strict-dynamic`, Trusted Types, saneador de Angular, un solo `[innerHTML]` (`mu-rich-text`) | `e2e/security/csp.spec.ts` (cero violaciones en todas las rutas), regla de ESLint sobre `innerHTML` | W1c, W2a |
| T | Clickjacking | `frame-ancestors 'none'` y `X-Frame-Options: DENY` | Prueba de encabezados | W1c |
| T | HTML del SSR con datos de la API sin escapar | Angular escapa toda interpolación; el estado transferido se serializa escapado | Prueba con un título de noticia `</script><script>` en el escenario `xss` del mock | W1c |
| R | — | No hay acciones del usuario que negar | — | — |
| I | Fuga por `Referer` hacia MEGA o Discord | `Referrer-Policy: strict-origin-when-cross-origin`; `rel="noopener noreferrer"` en externos | Prueba de `mu-link` | W2a |
| I | Fuga de datos internos en errores del SSR | Página de error sin detalle; trazas solo en el log | Prueba del escenario `errors` | W1 |
| I | Seguimiento de usuarios | Sin cookies, sin terceros; Umami propio y sin cookies | Prueba: ninguna respuesta lleva `Set-Cookie` | W1c |
| D | Agotar el SSR con pedidos | Límite por IP en nginx, tiempo máximo de render, API cacheada | Prueba de carga corta en F7 | F7 |
| D | Ruta que nunca termina de renderizar (SSRF hacia adentro) | El SSR solo pide a `MU_API_ORIGIN`; no arma URL con datos del pedido | Revisión + Semgrep | W1 |
| E | Open redirect | No hay redirecciones con destino tomado de la URL | Semgrep | W1c |

### 2.2 Lectura de la API

Navegador o SSR → `GET /api/**` → caché → OpenMU o PostgreSQL.

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Otro sitio consume la API con el navegador de la víctima | No hay nada que robar (sin sesión); no se emite CORS; `Cross-Origin-Resource-Policy: same-origin` | Prueba: sin `Access-Control-Allow-Origin` | W1b |
| T | Inyección SQL por filtros del ranking | Los filtros no llegan a SQL: se aplican en memoria sobre la foto. Las únicas consultas son constantes con un `LIMIT` parametrizado | ArchUnit (JDBC solo en `persistence`), revisión | W3a |
| T | Envenenar la caché con parámetros | Claves de caché sin datos del pedido; parámetros validados contra el contrato | Pruebas de validación | W3a |
| I | El ranking expone cuenta, email o IP | Las vistas no tienen esas columnas; `web_readonly` no puede leer las tablas | Prueba de permisos con Testcontainers | W3a |
| I | Fuga de nombres de cuenta desde MuControl `/players/online` | El adaptador solo deserializa `characterName` | Prueba del adaptador | W3a |
| I | Mensajes de error con detalle interno | Un solo `ApiExceptionHandler`; `server.error.include-*: never` | Prueba: un 500 forzado no trae clases ni SQL | W1b |
| D | Scraping o ráfagas que llegan al juego | Caché con último valor bueno, tres consultas cada 5 min pase lo que pase, cortacircuitos, límite en nginx | Prueba: 1000 pedidos → 1 llamada al juego | W3a |
| D | Paginación abusiva | `size` ≤ 100, `page` ≤ 10 000, foto con tope `max-entries` | Pruebas de validación | W3a |
| E | Usar la API key para algo más | La key solo tiene tres permisos; OpenMU la rechaza para el resto | Prueba manual en W3c: `GET ranking` con la key da 403 | W3c |

### 2.3 Registro de cuenta

Navegador → `POST /api/accounts` → Turnstile → HIBP → OpenMU.

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Bots que crean cuentas en masa | Turnstile verificado en el servidor, límite por IP y por nombre, freno global | Pruebas de abuso | W3c |
| S | Reusar un token de Turnstile | Cloudflare lo invalida al verificarlo; se verifica `hostname` y `action` | Prueba con WireMock | W3c |
| S | Falsear la IP con `X-Forwarded-For` | Solo se confía en el encabezado si viene del proxy configurado | Prueba | W3c |
| T | CSRF: otro sitio dispara un alta desde el navegador de la víctima | Fetch Metadata, `Origin` exacto, solo JSON (§6) | Pruebas de `FetchMetadataFilter` y `OriginFilter` | W1b |
| T | Campos de más o tipos raros en el cuerpo | `additionalProperties: false`, Bean Validation, cuerpo máximo de 8 KB | Pruebas de validación | W3c |
| R | «Yo no creé esa cuenta» | Evento de seguridad con hora, nombre, IP truncada y `traceId` | Prueba del registro de eventos | W3c |
| I | La contraseña queda en un log, una traza o una excepción | `char[]`, `toString()` propio, cuerpo del pedido nunca registrado, regla de Semgrep | Prueba: se busca la contraseña en la salida de logs del test | W3c |
| I | La contraseña sale hacia HIBP | Solo viajan los primeros 5 caracteres del SHA-1 (k-anonimato) | Prueba del adaptador | W3c |
| I | Enumerar usuarios | El nombre se revela (§9); se acota con Turnstile y límites. El email no se verifica | Pruebas de abuso | W3c |
| I | Contraseñas débiles o filtradas | Mínimo 8, HIBP, medidor de fuerza (§8) | Pruebas | W3c, W4f |
| D | Saturar a OpenMU con altas | Máximo 10 altas simultáneas, 60 por minuto, tiempo de espera de 5 s, sin reintentos | Prueba de carga | W3c |
| D | Doble envío crea dos cuentas o deja un resultado dudoso | `Idempotency-Key` | Prueba de concurrencia | W3c |
| E | La web crea cuentas con privilegios | La API Website crea siempre cuentas `Normal`; la web no manda ni puede mandar el estado | Lectura del código de OpenMU, prueba manual | W3c |

### 2.4 Contenido en Markdown

`web/content/*.md` → Markdown a HTML → `bodyHtml` → `mu-rich-text`.

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Publicar una noticia falsa | El contenido solo entra por el repo (revisión de PR); el directorio se monta de solo lectura | Compose: `:ro` | F8 |
| T | Script o `javascript:` dentro de un Markdown | Lista de permitidos en el servidor + saneador de Angular + CSP + Trusted Types (cuatro barreras) | Prueba con un Markdown hostil en el mock y en el back | W1, W3b |
| T | Enlace externo que controla la pestaña de origen | `rel="noopener noreferrer"` agregado por el servidor | Prueba del renderizador | W3b |
| I | Imagen externa que avisa quién leyó la nota | `src` solo interno; `img-src 'self'` en la CSP | Prueba de CSP | W1c |
| D | Un archivo roto tumba el sitio | Se excluye y se registra; la CI valida todo `web/content` | Prueba | W3b |
| E | Lectura de archivos fuera de `content/` por un `slug` | El `slug` se busca en el índice en memoria; nunca se arma una ruta de archivo con él | Prueba con `../` | W3b |

### 2.5 Descargas y manifiesto del launcher

`GET /api/downloads`, `GET /api/client/manifest` → MEGA u otro alojamiento.

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Enlace de descarga cambiado por uno malicioso | El enlace sale de la configuración del back, no de contenido editable; solo `https://`; SHA-256 publicado al lado | Validación al arrancar | W3b |
| T | El archivo en MEGA se reemplaza | El SHA-256 del sitio deja de coincidir; la página explica cómo verificarlo | Texto de la página | W4e |
| T | Manifiesto que hace escribir fuera de la carpeta del cliente | `path` relativo, sin `..` ni rutas absolutas (patrón del contrato, validado al arrancar) | Prueba de validación | W3b |
| T | Manifiesto alterado en tránsito | TLS. La firma del manifiesto es tarea del proyecto del launcher (D9) | — | Fuera de alcance |
| I | — | Son datos públicos | — | — |
| D | Descargas que tiran el sitio | La web no sirve los archivos | — | — |

Riesgo que queda anotado: el launcher va a confiar en lo que diga el manifiesto. Antes de
publicarlo hay que decidir cómo se firma (recomendación: firma separada con una clave que
no esté en el servidor web). Va al proyecto del launcher.

### 2.6 Cadena de suministro y CI

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Paquete con nombre parecido o dependencia nueva maliciosa | Lockfiles obligatorios (`npm ci`, verificación de dependencias de Gradle), Renovate con PR revisado, lista corta de dependencias de ejecución (`02-frontend.md` §10) | CI | W1, W1b |
| T | Una Action de terceros cambia bajo la misma etiqueta | Actions fijadas por SHA completo | Regla en la CI (`zizmor` o `actionlint`) | W1c |
| T | Scripts de instalación de npm | `ignore-scripts=true` en `.npmrc`; lista explícita de los que se permiten | CI | W1 |
| T | La imagen publicada no es la que se construyó | Firma con cosign (sin clave, por OIDC) y atestación de procedencia | `cosign verify` en el despliegue | W1c, F8 |
| I | Un secreto subido al repo | Gitleaks en la CI y como hook local; protección de push de GitHub | CI | W1c |
| I | Un workflow filtra `GITHUB_TOKEN` | `permissions: {}` por defecto y permisos mínimos por job; sin `pull_request_target` | Revisión del workflow | W1c |
| D | — | — | — | — |
| E | Vulnerabilidad conocida en una dependencia o en la imagen base | OSV-Scanner, Trivy, CodeQL, Semgrep | CI | W1c |

### 2.7 Operación

| STRIDE | Amenaza | Control | Se verifica en | Unidad |
| --- | --- | --- | --- | --- |
| S | Alguien entra a un servicio interno desde afuera | Solo nginx publica puertos; redes separadas | Prueba del compose: `docker compose config` sin `ports` en lo interno | F8 |
| T | Escape o persistencia dentro de un contenedor | Sin root, sistema de archivos de solo lectura, sin capacidades, `no-new-privileges` | Trivy config sobre el compose | F8 |
| R | No se puede reconstruir un incidente | Eventos de seguridad estructurados y con `traceId` (§14) | Revisión en F7 | F7 |
| I | **MuControl expuesto** | Ver el hallazgo de abajo | Compose | F8 |
| I | Secretos en variables de entorno o en la imagen | Docker secrets montados como archivos | Trivy, Gitleaks | F8 |
| D | Un contenedor se come la máquina del juego | Límites de memoria y CPU por servicio | Compose | F8 |
| E | La web migra la base con permisos de dueño | Flyway corre aparte, con otra credencial que la aplicación no tiene | Compose y configuración | W3a |

**Hallazgo (2026-11-30): MuControl tiene lecturas sin autenticación.** `GET /api/v1/servers`,
`/players/online` (devuelve nombres de **cuenta** y dinero de los personajes),
`/events`, `/plugins` y `/plugins/{typeId}/configuration` (configuración cruda de los
plugins) responden sin token. Hoy MuControl solo escucha en `127.0.0.1:8082` y ningún nginx
lo enruta, así que no está expuesto. Regla permanente: **MuControl nunca se publica ni se
pone detrás del nginx público**, y el contenedor del back es el único de la web que entra a
esa red. Cerrar esas lecturas es un cambio del lado del juego que se recomienda en el
informe.

---

## 3. Riesgos aceptados

| Riesgo | Por qué se acepta | Compensación |
| --- | --- | --- |
| Contraseñas de 4 a 20 caracteres (mínimo decidido por el usuario el 2026-11-30) (NIST rev. 4 pide 15 como mínimo para un solo factor y admitir 64) | El paquete de login del cliente del juego corta en 20, y en el juego se escribe a mano | HIBP, límite de intentos, bloqueo por intentos fallidos de OpenMU, passkeys en la Fase 9 |
| El registro revela si un nombre de usuario existe | Un nombre tiene que ser único | Turnstile + límites; el nombre de usuario no es el del personaje |
| El email no se verifica | La web no manda correos | Se dice en la página; verificación por email como mejora futura |
| HIBP caído deja pasar el alta (`fail-open`) | Que un tercero caído no frene la apertura | Métrica y alerta; se puede pasar a `fail-open: false` |
| Caché, límites e idempotencia en memoria | Un solo nodo | Se pierden al reiniciar; ningún efecto de seguridad duradero |

---

## 4. CSP estricta con nonces

### 4.1 Por qué nonce y no hash ni `'self'`

- `script-src 'self'` no alcanza: Angular con SSR emite scripts en línea (la repetición de
  eventos) y estilos en línea (el CSS crítico y el de los componentes).
- Los hashes sirven para HTML estático, pero las páginas renderizadas por pedido cambian.
- `autoCsp` de Angular CLI es para aplicaciones sin SSR.
- Un nonce por respuesta, con `'strict-dynamic'`, es lo que recomienda la guía de CSP
  estricta: solo corre lo que el servidor marcó.

### 4.2 El mecanismo del nonce marcador

El problema: un nonce tiene que ser distinto en cada respuesta, pero las páginas de la wiki
están prerenderizadas (son archivos) y no se pueden volver a renderizar por pedido.

La solución es una sola para todo el HTML (ADR 0021):

1. Angular renderiza **siempre** con un nonce marcador. `app.config.server.ts` provee
   `CSP_NONCE` con el valor de `MU_NONCE_PLACEHOLDER`. Angular lo pone en cada `<script>` y
   `<style>` que emite.
2. El marcador es aleatorio y se genera **en cada build** (`scripts/gen-nonce-placeholder.ts`
   escribe 32 bytes en `dist/server/nonce-placeholder`). No está en el repo ni en la carpeta
   pública. El prerender y el servidor leen el mismo archivo.
3. `server.ts` tiene un único punto de salida de HTML. Para cada respuesta `text/html`,
   renderizada o leída del disco, genera `nonce = base64(randomBytes(16))`, reemplaza todas
   las apariciones del marcador y pone el encabezado `Content-Security-Policy` con ese nonce.
4. El HTML sale con `Cache-Control: no-store` para cachés compartidas: una respuesta con
   nonce no se reutiliza entre usuarios.

```ts
// src/server.ts (extracto)
function sendHtml(res: Response, html: string, route: string): void {
  const nonce = randomBytes(16).toString('base64');
  res.setHeader('Content-Security-Policy', buildCsp(nonce, route));
  res.setHeader('Cache-Control', 'private, no-cache');
  res.type('html').send(html.replaceAll(NONCE_PLACEHOLDER, nonce));
}
```

Por qué es seguro reemplazar texto:

- Para colar un script, un atacante necesitaría inyectar HTML **y** conocer el marcador. El
  marcador nunca llega al navegador (siempre sale reemplazado) y cambia en cada build.
- Angular escapa las interpolaciones: aunque un dato de la API contuviera el marcador,
  saldría como texto, y una prueba lo cubre (el escenario `xss` del mock incluye el marcador
  dentro de un título).
- Si el archivo del marcador falta, el servidor no arranca. No hay modo «sin CSP».

Alternativa si el reemplazo diera problemas en W1c: pasar la wiki a `RenderMode.Server` y
usar el nonce del pedido directamente. Se pierde el prerender, no la CSP.

### 4.3 La política

Para todas las rutas:

```text
default-src 'none';
script-src 'nonce-{N}' 'strict-dynamic';
style-src-elem 'self' 'nonce-{N}';
style-src-attr 'none';
img-src 'self' data:;
font-src 'self';
connect-src 'self';
manifest-src 'self';
worker-src 'none';
frame-src 'none';
object-src 'none';
base-uri 'self';
form-action 'self';
frame-ancestors 'none';
upgrade-insecure-requests;
require-trusted-types-for 'script';
trusted-types angular angular#bundler mu-script-url;
report-to csp
```

Solo en `/registro` se agrega Turnstile:

```text
script-src 'nonce-{N}' 'strict-dynamic' https://challenges.cloudflare.com;
frame-src https://challenges.cloudflare.com;
```

| Directiva | Por qué |
| --- | --- |
| `default-src 'none'` | Todo lo que no está en la lista está prohibido |
| `'strict-dynamic'` | Los trozos que carga Angular heredan la confianza del script con nonce; no hace falta listar rutas |
| Sin `'unsafe-inline'` ni `'unsafe-eval'` en scripts | Es el punto de la política |
| `style-src-elem` con nonce | Los `<style>` de Angular llevan el nonce; las hojas propias son `'self'` |
| `style-src-attr 'none'` | Ninguna plantilla usa atributos `style` ni `[style.…]` (regla de `00-comun.md` y de ESLint). Los valores por elemento van en CSS. Escribir propiedades con `style.setProperty` desde código no es un atributo y sigue permitido. Si W1c comprueba que Angular emite por su cuenta algún atributo `style` en el SSR que no se puede evitar, la salida aprobada es `'unsafe-inline'` **solo** en `style-src-attr`, anotada como riesgo aceptado |
| `img-src 'self' data:` | Arte, íconos de items y los SVG en `data:` que genera el CSS |
| `connect-src 'self'` | La API es del mismo origen; no hay terceros |
| `base-uri 'self'` | `index.html` tiene `<base href="/">`; un `<base>` hacia otro origen sigue bloqueado |
| `upgrade-insecure-requests` | En todos los builds menos `mock`, que se prueba por HTTP, también desde un celular |
| `worker-src 'none'` | No hay service worker en la Etapa A (ADR 0015) |
| `report-to csp` | Las violaciones van a `POST /csp-report` del servidor Node, que las registra con muestreo. Encabezado `Reporting-Endpoints: csp="/csp-report"` |

`buildCsp(nonce, route)` vive en `src/server/csp.ts`, es una función pura y tiene pruebas:
es el único lugar donde está escrita la política.

En desarrollo (`ng serve`) la política es la misma más `connect-src ws:` para la recarga en
caliente. No hay un modo «solo informar» permanente.

### 4.4 Cómo se prueba

- `e2e/security/csp.spec.ts` recorre todas las rutas en cada escenario, escucha
  `securitypolicyviolation` y la consola, y exige cero violaciones.
- Comprueba que dos pedidos a la misma ruta traen nonces distintos y que el marcador no
  aparece en ninguna respuesta.
- Inyecta un `<script>` sin nonce con `page.evaluate` y comprueba que no corre.
- Corre también sobre una página prerenderizada de la wiki.

---

## 5. Trusted Types

`require-trusted-types-for 'script'` hace que el navegador rechace cualquier asignación de
texto a un destino peligroso (`innerHTML`, `script.src`, `eval`). Solo pasan los valores
creados por una política con nombre.

- Políticas permitidas: `angular` (la que usa el framework para su saneador),
  `angular#bundler` (carga diferida de trozos) y una propia, `mu-script-url`, que crea
  `ScriptLoaderService` y solo acepta las direcciones de `ALLOWED_SCRIPT_ORIGINS`.
- **No** se permite `angular#unsafe-bypass`: el código no puede usar
  `bypassSecurityTrust…`. Una regla de ESLint lo prohíbe y, sin la política, el navegador
  lo bloquearía igual.
- `mu-rich-text` es el único `[innerHTML]` del proyecto y pasa por el saneador de Angular.
- Dependencias: CDK y `@ngrx/signals` no escriben HTML. Cualquier dependencia nueva que lo
  haga necesita un ADR.
- Turnstile: su script se carga solo en `/registro`. W4f verifica que funcione con Trusted
  Types activos; si creara una política propia, se agrega **ese nombre** a `trusted-types`
  solo en esa ruta. No se desactiva la directiva.
- Navegadores sin soporte ignoran la directiva; quedan cubiertos por la CSP y el saneador.

---

## 6. Encabezados

| Encabezado | Valor | Lo pone |
| --- | --- | --- |
| `Content-Security-Policy` (HTML) | §4.3 | Node (`server.ts`) |
| `Content-Security-Policy` (API) | `default-src 'none'; frame-ancestors 'none'` | Spring Security |
| `Reporting-Endpoints` | `csp="/csp-report"` | Node |
| `Strict-Transport-Security` | `max-age=63072000; includeSubDomains; preload` | nginx (solo con TLS, F8) |
| `X-Content-Type-Options` | `nosniff` | nginx |
| `X-Frame-Options` | `DENY` | nginx |
| `Referrer-Policy` | `strict-origin-when-cross-origin` (HTML); `no-referrer` (API) | nginx; Spring |
| `Permissions-Policy` | `accelerometer=(), autoplay=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=(), browsing-topics=()` | nginx |
| `Cross-Origin-Opener-Policy` | `same-origin` | nginx |
| `Cross-Origin-Resource-Policy` | `same-origin` | nginx; Spring en la API |
| `Cross-Origin-Embedder-Policy` | No se pone | El iframe de Turnstile no lo admite y el sitio no usa `SharedArrayBuffer` |
| `X-DNS-Prefetch-Control` | `off` | nginx |
| `Cache-Control` (HTML) | `private, no-cache` | Node |
| `Cache-Control` (estáticos con hash) | `public, max-age=31536000, immutable` | Node |
| `Cache-Control` (API) | Tabla de `04-contrato.md` §5 | Spring |
| `Server`, `X-Powered-By` | `Server: nginx` sale sin versión (`server_tokens off`; quitar el nombre pide un módulo que la imagen oficial no trae). `X-Powered-By` se quita (`app.disable('x-powered-by')`) | nginx; Node |
| `Set-Cookie` | **Ninguno** | — |

- En `/api/`, `Referrer-Policy` y `Cross-Origin-Resource-Policy` son de Spring (Etapa B): el
  servidor de mocks no los pone.
- Los encabezados de nginx están en un solo archivo
  (`deploy/nginx/snippets/security-headers.conf`) que se incluye en cada `location`: en
  nginx, un `add_header` en un bloque interno anula los del bloque de afuera, y así no se
  pierde ninguno.
- nginx no pone la CSP del HTML: no conoce el nonce. Si el SSR cayera, la página de error
  estática de nginx lleva `default-src 'none'; style-src 'self'`.
- `e2e/security/headers.spec.ts` comprueba la tabla completa sobre el compose. En F8 se
  mide con securityheaders (objetivo A+) y Mozilla Observatory.

---

## 7. Sesiones, BFF y CSRF

### 7.1 Hoy: sin sesión

La versión 1 no tiene login. El sitio **no emite ninguna cookie** y el navegador no guarda
ningún token (ADR 0023). El patrón BFF ya está en la forma: el navegador solo habla con el
propio origen, y la única credencial que existe (la API key de OpenMU) vive en el back.

Lo que se guarda en el navegador es `localStorage` con dos preferencias (aviso cerrado y
«reducir animaciones»). No son datos personales ni identifican a nadie; por eso no hace
falta un banner de cookies.

### 7.2 CSRF sin cookies

Un ataque CSRF usa las credenciales que el navegador manda solo. Sin cookies no hay
credenciales, así que el ataque clásico no existe. Queda un caso: otro sitio hace que el
navegador de un visitante mande un `POST /api/accounts` para crear cuentas con la IP de ese
visitante. Tres controles independientes lo cierran:

| Control | Qué hace | Por qué funciona |
| --- | --- | --- |
| Fetch Metadata | Rechaza `Sec-Fetch-Site: cross-site` en `/api/**` | El navegador pone ese encabezado; una página no puede falsearlo |
| `Origin` exacto | En métodos no seguros, `Origin` tiene que ser el del sitio | Lo mismo |
| Solo `application/json` | Un formulario HTML no puede mandar JSON, y un `fetch` con JSON entre orígenes dispara un preflight que nadie responde | No se emite CORS |

Además, el alta exige un token de Turnstile emitido para el propio dominio.

Por eso el `CsrfFilter` de Spring Security está desactivado a propósito: su token protege
una sesión que no existe, y habría obligado a emitir una cookie. La decisión está escrita en
el código y en el ADR, para que nadie lo lea como un descuido.

### 7.3 Fase 9: cuando haya login

| Tema | Decisión prevista |
| --- | --- |
| Sesión | En el servidor (Spring Session), nunca un JWT en el navegador |
| Cookie | `__Host-mu_session`; `Secure`; `HttpOnly`; `SameSite=Lax`; `Path=/`; sin `Domain` |
| Duración | 30 min de inactividad, 12 h como máximo; el identificador rota al iniciar sesión |
| CSRF | Se activa el `CsrfFilter` con el token en cookie (`__Host-XSRF-TOKEN`) y el soporte XSRF del `HttpClient` de Angular. Fetch Metadata y `Origin` se mantienen |
| Credenciales | Passkeys (WebAuthn de Spring Security) como método principal; contraseña del juego como respaldo, validada por `POST /api/website/login` de OpenMU, que ya limita los intentos |
| Permiso extra | La API key suma `website_login`, `website_character` y `website_change_password` |
| HTML | Las páginas con datos de la cuenta no se cachean ni se prerenderizan |

Nada de esto se construye ahora. Queda escrito para que la versión 1 no tome decisiones que
lo impidan.

---

## 8. Turnstile

- El widget se carga solo en `/registro`, de forma diferida y con el script oficial.
- El navegador obtiene un token y lo manda en `turnstileToken`. **El token no prueba nada
  hasta que el servidor lo verifica.**
- El back llama a `siteverify` con el secreto, el token y la IP. Acepta solo si `success` es
  verdadero, `hostname` es el del sitio y `action` es `register`.
- Un token se puede verificar una vez y vence a los 5 minutos. Si el alta falla por otro
  motivo, el front reinicia el widget y pide otro.
- Si Turnstile no responde en 3 s: 503 `unavailable`. **No** se deja pasar: es el control
  principal contra bots.
- El secreto es un Docker secret.

Claves de prueba de Cloudflare, para desarrollo, el mock y la CI:

| Clave pública | Comportamiento |
| --- | --- |
| `1x00000000000000000000AA` | Siempre pasa, visible |
| `2x00000000000000000000AB` | Siempre bloquea |
| `3x00000000000000000000FF` | Fuerza el desafío interactivo |

| Secreto | Comportamiento |
| --- | --- |
| `1x0000000000000000000000000000000AA` | `siteverify` siempre acepta |
| `2x0000000000000000000000000000000AA` | `siteverify` siempre rechaza |

En la Etapa A, el mock devuelve la clave que siempre pasa en `GET /api/site`, y el escenario
`turnstile-fails` (lo agrega W4f) devuelve la que bloquea y responde 422 `turnstile-failed`.
Las pruebas de la CI no dependen de la red: el script de Turnstile se sirve desde un doble
local en Playwright.

---

## 9. Contraseñas y enumeración

### 9.1 Reglas (ADR 0024)

| Regla | Valor | Origen |
| --- | --- | --- |
| Largo | 4 a 20 | El máximo lo impone el paquete de login del cliente (20). El mínimo, `secciones.md` |
| Caracteres | ASCII imprimible (`\x20` a `\x7E`) | Lo que el cliente del juego puede escribir y mandar |
| Composición | Ninguna regla (ni mayúsculas ni símbolos obligatorios) | NIST 800-63B rev. 4 |
| Filtradas | Se rechazan las que aparecen en HIBP | NIST 800-63B rev. 4 |
| Vencimiento | No vencen | NIST 800-63B rev. 4 |
| Pegar y gestores | Permitidos; `autocomplete="new-password"` | NIST 800-63B rev. 4 |
| Mostrar | Botón para ver lo escrito | NIST 800-63B rev. 4 |
| Medidor | Orienta, no bloquea | UX |
| Hash | BCrypt, lo hace OpenMU | La web nunca guarda la contraseña |

Desviación documentada: NIST rev. 4 pide 15 caracteres como mínimo cuando la contraseña es
el único factor, y admitir al menos 64. El juego corta en 20. Compensaciones: HIBP, límites
de intentos en la web y en OpenMU, y passkeys para el panel web en la Fase 9. El informe le
pregunta al usuario si quiere subir el mínimo a 10.

### 9.2 HIBP por rango

1. El back calcula el SHA-1 de la contraseña.
2. Pide `GET https://api.pwnedpasswords.com/range/{primeros 5}` con `Add-Padding: true`.
3. Busca el resto del hash en la respuesta, en memoria.

A HIBP le llegan cinco caracteres hexadecimales que comparten cientos de contraseñas
distintas. La contraseña y su hash completo nunca salen del proceso. Las respuestas por
prefijo se cachean 24 h.

### 9.3 Enumeración

| Dato | ¿Se revela? | Por qué |
| --- | --- | --- |
| Si un nombre de usuario existe | Sí, al registrarse (409) | Tiene que ser único. Acotado por Turnstile y por 3 intentos cada 10 min por nombre y 5 por IP |
| Si un email está en uso | No | No se verifica: OpenMU no lo exige único y la web no manda correos |
| Sugerencias de nombre | No dicen si están libres | Se generan sin consultar |
| Nombre de usuario de un personaje del ranking | No | Las vistas no lo tienen |

No hay un endpoint de «¿está disponible?»: sería un oráculo sin Turnstile.

---

## 10. Secretos

| Secreto | Dónde vive | Quién lo usa |
| --- | --- | --- |
| API key Website de OpenMU | Docker secret `openmu_website_api_key` | Back |
| Secreto de Turnstile | Docker secret `turnstile_secret_key` | Back |
| Contraseña de `web_readonly` | Docker secret | Back |
| Contraseña de `web_owner` | Solo en la máquina de quien migra; nunca en el compose de la aplicación | Paso de migración |
| Certificado TLS | Volumen del proxy (F8) | nginx |

- Los secretos se montan como archivos en `/run/secrets/` y Spring los lee con
  `spring.config.import: configtree:/run/secrets/`. **No van como variables de entorno**
  (se ven en `docker inspect` y en volcados).
- En el repo solo existe `deploy/.env.example`, con nombres y valores de ejemplo.
- Gitleaks corre en cada PR y como hook de `pre-commit`. Un secreto que llegue al repo se
  considera filtrado: se rota, no se borra del historial y listo.
- La API key se crea en el panel de administración de OpenMU con el rol WebManager y solo
  los permisos `website_status`, `website_register` y `website_events`. Rotarla es crear
  otra, cambiar el secreto y borrar la vieja.
- El front no tiene secretos. La clave pública de Turnstile es pública por diseño.
- En la CI no hay secretos de producción. La firma de imágenes usa OIDC, sin claves
  guardadas.

---

## 11. Redes y contenedores

```yaml
# deploy/compose.yaml (extracto)
networks:
  edge:                       # nginx y nada más con puerto publicado
  app:    { internal: true }  # nginx <-> SSR <-> back
  game:   { external: true }  # la red del compose de OpenMU; solo entra el back
```

| Servicio | Redes | Puerto publicado |
| --- | --- | --- |
| `nginx` | `edge`, `app` | 80 y 443 |
| `frontend` (SSR) | `app` | Ninguno |
| `backend` | `app`, `game` | Ninguno |
| OpenMU, MuControl, PostgreSQL | `game` | Los que ya tiene el compose del juego, en `127.0.0.1` |

Salidas a internet: solo el back, hacia `challenges.cloudflare.com` y
`api.pwnedpasswords.com`. El SSR no necesita salir.

Endurecimiento de cada contenedor de la web:

```yaml
    user: "10001:10001"
    read_only: true
    tmpfs: [/tmp]
    cap_drop: [ALL]
    security_opt: [no-new-privileges:true]
    pids_limit: 256
    mem_limit: 512m
    cpus: 1.0
    healthcheck: { … }
```

- Imágenes multi-etapa: lo que corre no tiene compilador, gestor de paquetes ni shell
  cuando la base lo permite (distroless para Java y Node; nginx sin privilegios).
- Base fijada por digest, no por etiqueta. Renovate la actualiza.
- nginx: `limit_req` de 20 pedidos por segundo por IP con ráfaga de 40 en general y 2 por
  segundo en `/api/accounts`; `client_max_body_size 8k` en `/api`; tiempos de espera cortos.
- `web/content` y la configuración se montan con `:ro`.

---

## 12. Base de datos

Detalle y SQL en `03-backend.md` §7.3. Lo que importa para la seguridad:

- La aplicación usa `web_readonly`: solo `SELECT` sobre `web.ranking_characters`,
  `web.ranking_guilds` y `web.ranking_pk`. No puede leer `data."Account"` ni ninguna tabla.
- Las vistas no tienen columnas de cuenta, email, IP ni ids internos.
- `default_transaction_read_only = on` y `statement_timeout = 3s` en el rol.
- La aplicación **no escribe en ninguna base**. No hay tablas de la web.
- Las migraciones de las vistas corren aparte, con `web_owner`, que la aplicación no tiene.
- Todas las consultas son constantes; el único parámetro es un `LIMIT`.
- La conexión a PostgreSQL va por la red interna de Docker. Si en F8 la base queda en otro
  host, TLS obligatorio (`sslmode=verify-full`).

---

## 13. Controles en la CI

| Control | Herramienta | Cuándo | ¿Bloquea el merge? |
| --- | --- | --- | --- |
| Secretos | Gitleaks | Cada PR y hook local | Sí |
| Análisis estático | CodeQL (TypeScript y Java) | Cada PR y semanal | Sí, con hallazgos altos o críticos |
| Reglas propias y de framework | Semgrep (Angular, Spring, más las del proyecto) | Cada PR | Sí, con severidad `ERROR` |
| Dependencias vulnerables | OSV-Scanner sobre los lockfiles | Cada PR y diario | Sí con críticas o altas que tengan arreglo; informa el resto |
| Imagen | Trivy (vulnerabilidades y configuración) | Al construir la imagen | Sí con críticas o altas con arreglo |
| Dockerfile y compose | Trivy config, Hadolint | Cada PR que los toque | Sí |
| Workflows | `actionlint` y `zizmor`; SHA fijados; `permissions` mínimos | Cada PR que los toque | Sí |
| Inventario | SBOM CycloneDX del front y del back | Cada build de imagen | No; se adjunta al artefacto |
| Firma | cosign sin clave (OIDC) | Al publicar una imagen | Sí, en el despliegue: sin firma válida no se levanta |
| Procedencia | Atestación de artefactos de GitHub (SLSA) | Al publicar una imagen | Informa |
| Prueba dinámica | OWASP ZAP baseline contra el compose | Cada PR a la rama de integración | Sí con alertas altas; informa las medias |
| Prueba dinámica completa | ZAP full + validador de ataque al registro | F7 | Cierre de fase |
| Encabezados y CSP | `e2e/security/*.spec.ts` | Cada PR | Sí |
| Actualizaciones | Renovate, agrupadas por semana; las de seguridad, enseguida | Continuo | — |
| Licencias | `license-checker` y el plugin de licencias de Gradle, lista de permitidas | Cada PR | Sí |

Reglas de Semgrep propias (`web/.semgrep/`), todas bloqueantes:

| Regla | Qué prohíbe |
| --- | --- |
| `mu-no-bypass-security-trust` | `bypassSecurityTrust*` en el front |
| `mu-no-inner-html` | `innerHTML` y `[innerHTML]` fuera de `mu-rich-text` |
| `mu-no-log-credentials` | Registrar `CreateAccountRequest`, `password`, `turnstileToken` o la API key |
| `mu-no-string-sql` | Concatenar cadenas en `JdbcClient.sql(...)` |
| `mu-no-user-url` | Armar la URL de un `RestClient` o de un `fetch` del SSR con datos del pedido |
| `mu-no-open-redirect` | Redirigir a un destino tomado de un parámetro |
| `mu-no-http-links` | `http://` en configuración de ejemplo y contenido |

Una supresión (`nosemgrep`, `// eslint-disable`, `@SuppressWarnings`) lleva al lado el
motivo, y el validador las revisa una por una.

---

## 14. Registro de eventos de seguridad

Logs estructurados en JSON, con `event.category: security` y el `traceId`.

| Evento | Datos | Alerta |
| --- | --- | --- |
| `registration.created` | Nombre de usuario, IP truncada | Más de 30 por minuto |
| `registration.rejected` | Motivo (`taken`, `compromised`, `turnstile`, `validation`), IP truncada | Más de 50 `turnstile` en 5 min |
| `registration.rate_limited` | Balde, IP truncada | Más de 100 en 5 min |
| `request.blocked` | Motivo (`fetch_metadata`, `origin`, `content_type`), ruta | Más de 20 en 5 min |
| `gameserver.auth_failed` | Operación (401 o 403 de OpenMU) | Siempre: la key fue revocada o cambiaron sus permisos |
| `gameserver.circuit_open` | — | Siempre |
| `csp.violation` | Directiva, URI bloqueada, ruta (muestreado) | Pico sobre la línea de base |
| `hibp.unavailable` | — | Más de 10 en 10 min |
| `content.invalid` | Archivo | Siempre |

Nunca se registran: contraseñas, tokens de Turnstile, la API key, emails, el cuerpo de un
pedido, ni la IP completa (se trunca a /24 en IPv4 y /48 en IPv6).

Las alertas se definen en Grafana, en el stack `otel-lgtm` que ya existe. Retención de logs:
30 días.

---

## 15. Divulgación y privacidad

`public/.well-known/security.txt`:

```text
Contact: mailto:seguridad@<dominio>
Expires: <un año desde el despliegue>
Preferred-Languages: es, en
Canonical: https://<dominio>/.well-known/security.txt
Policy: https://<dominio>/legal/privacidad#seguridad
```

- El README tiene la política de divulgación responsable: a quién escribir, qué incluir,
  que no se persigue la investigación de buena fe y que no hay recompensas en dinero.
- `Expires` se renueva en cada despliegue; una prueba de la CI falla si le quedan menos de
  30 días.
- El contacto y el dominio dependen de D6 (pendiente).

Privacidad: sin cookies de seguimiento ni terceros; estadísticas con Umami propio y sin
cookies; la página de Privacidad dice qué se guarda (usuario, email, hash) y cómo pedir el
borrado. El email lo guarda OpenMU, no la web.

---

## 16. Mapeo a OWASP ASVS 5.0, nivel 2

Estado: **Aplica** (se implementa), **Parcial** (aplica en parte; se dice cuál) o **No
aplica** (con el motivo). `web/docs/security/asvs.md` baja esta tabla a cada requisito con
su evidencia; se completa a medida que las unidades se integran y se cierra en F7.

| Capítulo | Estado | Control principal | Unidad |
| --- | --- | --- | --- |
| V1 Codificación y saneamiento | Aplica | Escape de Angular; un solo `[innerHTML]`; Markdown saneado con lista de permitidos en el servidor; SQL constante y parametrizado; sin `eval` ni deserialización de tipos abiertos | W2a, W3a, W3b |
| V2 Validación y lógica de negocio | Aplica | Contrato con restricciones → Zod en el front y Bean Validation en el back; `additionalProperties: false`; límites de pedidos; orden de pasos del registro; idempotencia | W3c, W4f |
| V3 Seguridad del frontend web | Aplica | CSP con nonce y `strict-dynamic`, Trusted Types, encabezados de §6, sin recursos de terceros, `rel="noopener"`, sin cookies | W1c |
| V4 API y servicios web | Aplica | Solo JSON, `Content-Type` exigido, métodos acotados, ProblemDetail sin detalle interno, Fetch Metadata y `Origin`, sin CORS | W1b |
| V5 Manejo de archivos | No aplica | El sitio no recibe archivos y no sirve descargas: enlaza a un alojamiento externo. Lo único cercano es el `path` del manifiesto, validado | W3b |
| V6 Autenticación | Parcial | No hay login en la v1. Aplican los requisitos de **alta de credenciales**: largo, sin composición, verificación contra filtradas, pegar permitido, medidor. Desviación del largo documentada (§3). El resto llega con la Fase 9 | W3c, W4f |
| V7 Gestión de sesiones | No aplica | No hay sesiones ni cookies. Diseño previsto en §7.3 | Fase 9 |
| V8 Autorización | Parcial | No hay usuarios con permisos. Aplica el mínimo privilegio entre servicios: API key con tres permisos, `web_readonly`, `denyAll` por defecto en Spring Security | W1b, W3a, W3c |
| V9 Tokens autocontenidos | No aplica | No se emiten ni se consumen JWT ni tokens similares | — |
| V10 OAuth y OIDC | No aplica | No hay inicio de sesión federado. (La CI usa OIDC para firmar, fuera del alcance de ASVS de la aplicación) | — |
| V11 Criptografía | Parcial | Sin criptografía propia. Nonce y marcador con el generador seguro del sistema; SHA-1 solo como formato del protocolo de HIBP, no como protección; el hash de contraseñas lo hace OpenMU con BCrypt | W1c, W3c |
| V12 Comunicación segura | Aplica | TLS 1.2+ y HSTS hacia afuera; `https` obligatorio hacia Turnstile y HIBP con validación de certificado; red interna de Docker aislada entre servicios (TLS interno si la base queda en otro host) | F8 |
| V13 Configuración | Aplica | Secretos como archivos, nada en el repo; configuración validada al arrancar; Actuator en puerto interno; sin Swagger en producción; contenedores endurecidos; dependencias con lockfile y escaneo; SBOM | W1b, W1c, F8 |
| V14 Protección de datos | Aplica | La web no persiste datos personales; la contraseña solo existe en memoria durante el alta; `Cache-Control: no-store` en el registro y en errores; sin datos sensibles en URL, logs ni almacenamiento del navegador | W3c |
| V15 Arquitectura y código seguro | Aplica | Modelo de amenazas (§2); límites verificados con Modulith, ArchUnit y ESLint; capa anticorrupción; dependencias mínimas y con ADR; concurrencia acotada hacia el juego | W1, W1b |
| V16 Registro y manejo de errores | Aplica | Eventos de §14 con `traceId`; sin secretos ni datos personales en logs; un solo manejador de errores; falla cerrada en Turnstile y en la CSP | W1b, W3c, F7 |
| V17 WebRTC | No aplica | El sitio no usa WebRTC | — |

Lo que queda fuera del nivel 2 por decisión y está escrito como riesgo aceptado: el largo de
las contraseñas (V6) y la falta de verificación del email (V6).
