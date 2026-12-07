# Modelo de amenazas

Sale de [06-seguridad.md](../architecture/06-seguridad.md) §1 a §3 y desde acá se mantiene. Lo
que la implementación cambió respecto de ese documento está al final (§4); la columna
«Unidad» dice quién implementa cada control y [asvs.md](asvs.md) cuáles ya se comprobaron.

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
| T | CSRF: otro sitio dispara un alta desde el navegador de la víctima | Fetch Metadata, `Origin` exacto, solo JSON (`06-seguridad.md` §6) | Pruebas de `FetchMetadataFilter` y `OriginFilter` | W1b |
| T | Campos de más o tipos raros en el cuerpo | `additionalProperties: false`, Bean Validation, cuerpo máximo de 8 KB | Pruebas de validación | W3c |
| R | «Yo no creé esa cuenta» | Evento de seguridad con hora, nombre, IP truncada y `traceId` | Prueba del registro de eventos | W3c |
| I | La contraseña queda en un log, una traza o una excepción | `char[]`, `toString()` propio, cuerpo del pedido nunca registrado, regla de Semgrep | Prueba: se busca la contraseña en la salida de logs del test | W3c |
| I | La contraseña sale hacia HIBP | Solo viajan los primeros 5 caracteres del SHA-1 (k-anonimato) | Prueba del adaptador | W3c |
| I | Enumerar usuarios | El nombre se revela (`06-seguridad.md` §9); se acota con Turnstile y límites. El email no se verifica | Pruebas de abuso | W3c |
| I | Contraseñas débiles o filtradas | Mínimo 8, HIBP, medidor de fuerza (`06-seguridad.md` §8) | Pruebas | W3c, W4f |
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
| R | No se puede reconstruir un incidente | Eventos de seguridad estructurados y con `traceId` (`06-seguridad.md` §14) | Revisión en F7 | F7 |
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

## 4. Cambios respecto de 06 y notas de la implementación (unidad W1c)

Estos puntos ya están en `06-seguridad.md`; acá queda el motivo de cada uno.

### 4.1 Cambios de la política (`06` §4.3 y §5)

| Directiva | `06` | Implementado | Motivo |
| --- | --- | --- | --- |
| `base-uri` | `'none'` | `'self'` | `index.html` tiene `<base href="/">`; con `'none'` toda página violaba la política en Chromium, Firefox y WebKit. Un `<base>` hacia otro origen sigue bloqueado, que es lo que importa |
| `upgrade-insecure-requests` | Siempre | En todos los builds menos `mock` | El compose de la Etapa A se prueba por HTTP: la directiva pasaba scripts, estilos y fuentes a `https` (por IP de la red local en los tres motores; en WebKit también en `localhost`). Igual que HSTS, es del sitio con TLS. Una prueba de `buildCsp` fija las dos variantes |
| `trusted-types` | `angular angular#bundler`; «ninguna propia» (§5) | `angular angular#bundler mu-script-url` | `ScriptLoaderService` (`core/platform`) crea la política `mu-script-url`, que solo acepta direcciones de la lista `ALLOWED_SCRIPT_ORIGINS`. Es la única propia; sin ella no se puede cargar Turnstile con Trusted Types activos |

Sobre las políticas de la versión instalada (Angular 22.3.0): el código del navegador crea
`angular` y, solo si se usara `bypassSecurityTrust…`, `angular#unsafe-bypass` (no está en la
lista, así que el navegador la bloquea). El builder actual carga los trozos con `import()` y no
crea `angular#bundler`; se mantiene en la lista como pide `06`. El CDK crea
`angular#components` si `LiveAnnouncer` recibe un mensaje que no es texto: hoy nadie lo hace y
no está en la lista.

### 4.2 Cómo llega el nonce a todo lo que Angular emite

- `src/index.html` lleva `ngCspNonce` con un valor fijo (`server/nonce-token.ts`). Sin ese
  atributo, Angular no pone nonce en los `<script>` ni `<link>` del build, ni en el CSS crítico
  y su script de carga; `CSP_NONCE` solo alcanza a los estilos de componentes y a la
  repetición de eventos.
- Al terminar cada build, `scripts/gen-nonce-placeholder.ts` reemplaza ese valor en la salida
  por un marcador de 32 bytes aleatorios del mismo largo y lo guarda en
  `dist/frontend/server/nonce-placeholder`. El servidor compilado no arranca sin ese archivo.
- `@angular/ssr` agrega al final de cada página `<link rel="modulepreload">` sin nonce y sin
  opción para evitarlo: el servidor se lo pone solo a ese marcado exacto y a archivos del build.
  No se usó ningún hash ni `unsafe-inline`; no hay atributos `style` en el HTML.
- El atributo `ngcspnonce` queda legible en el DOM (Angular lo usa en el navegador). Leerlo con
  un selector CSS exigiría inyectar un estilo que ya tuviera el nonce.

### 4.3 Encabezados (`06` §6)

- `Cache-Control` de los archivos con hash lo pone Node (ya lo hacía y una prueba de W1n lo
  exige); nginx no lo repite. La tabla de `06` lo asigna a nginx.
- `Server: nginx` sigue saliendo, sin versión: `server_tokens off` no quita el nombre y la
  imagen oficial no trae el módulo que lo haría.
- En `/api/` nginx no manda `Referrer-Policy` ni `Cross-Origin-Resource-Policy`: son de Spring
  (Etapa B). El servidor de mocks no los pone.

### 4.4 Amenazas que se agregan

| Flujo | STRIDE | Amenaza | Control | Se verifica en |
| --- | --- | --- | --- | --- |
| 2.1 | S, E | Pedido con destino absoluto (`GET http://otro/api/x`): el reenvío `/api` del build `mock` llamaba a ese otro host | `originFormOnly` responde 400 a todo destino que no sea una ruta (una sola `/` inicial) | `server/request-target.spec.ts`, `tools/csp-wiring.spec.ts` |
| 2.1 | D | Un destino `//host` hacía fallar el render (500) y dejaba una traza en el log en cada pedido | El mismo control: 400 sin escribir en el log | Los mismos |
| 2.1 | S | `Host` falsificado en el render | `NG_ALLOWED_HOSTS`; el build `production` no arranca sin la lista ni con `*` | `server/startup.spec.ts`, prueba manual (400) |
| 2.1 | I | Un informe de violación con datos personales | `POST /csp-report` registra solo directiva, recurso sin credenciales ni consulta y ruta, con muestreo | `server/csp-report.spec.ts` |
