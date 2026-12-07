# 00 · Visión general

## 1. El sistema en cinco líneas

1. Es la web pública de MU Dynasty · Reforge, un servidor privado de MU Online (Season 6
   Ep. 3, sin resets): portada con la apertura, información, noticias, ranking, wiki,
   descargas y registro de cuentas.
2. El front es Angular 22 con render en el servidor; el back es un monolito modular en
   Spring Boot 4.1 que nunca escribe en una base de datos.
3. Entre los dos hay un contrato OpenAPI escrito a mano. De ahí salen el cliente del front,
   los mocks y la prueba de contrato del back.
4. Se construye en dos etapas: primero el front completo contra un servidor de mocks
   (Etapa A), después el back real con el mismo contrato (Etapa B).
5. La web no puede romper el juego: lee por vistas SQL de solo lectura y crea cuentas por la
   API Website de OpenMU con una clave de permisos mínimos.

---

## 2. C4 · Contexto

```mermaid
flowchart TB
  player([Jugador])
  editor([Administrador de contenido])
  launcher([Launcher<br/>proyecto aparte])

  web[Sitio web de MU Dynasty]

  openmu[(Servidor de juego OpenMU)]
  turnstile[Cloudflare Turnstile]
  hibp[Have I Been Pwned<br/>API de rango]
  mega[MEGA]
  community[Discord y canal de WhatsApp]

  player -- navega, se registra --> web
  editor -- edita Markdown y configuración en el repo --> web
  launcher -- GET /api/client/manifest --> web

  web -- estado, eventos, alta de cuentas, ranking --> openmu
  web -- valida el desafío del registro --> turnstile
  web -- consulta prefijos de hash de contraseñas --> hibp
  player -. descarga el cliente .-> mega
  player -. se suma .-> community
```

La web solo **enlaza** a MEGA, Discord y WhatsApp: no les manda datos ni
recibe nada de ellos. Las únicas integraciones de servidor a servidor son OpenMU, Turnstile
y HIBP.

---

## 3. C4 · Contenedores

### 3.1 Etapa B (destino)

```mermaid
flowchart TB
  browser[Navegador<br/>SPA de Angular hidratada]

  subgraph public[Red pública]
    nginx[nginx<br/>TLS, encabezados, compresión,<br/>estáticos e íconos de items]
  end

  subgraph internal[Red interna de Docker]
    ssr[Servidor Node del SSR<br/>render, nonce de la CSP]
    back[Back Spring Boot<br/>API /api, caché, límites]
    pg[(PostgreSQL de OpenMU<br/>esquema web: vistas ranking_*)]
    website[API Website de OpenMU<br/>/api/website]
    otel[otel-lgtm<br/>trazas, métricas, logs]
  end

  turnstile[Cloudflare Turnstile]
  hibp[HIBP]

  browser -- HTTPS --> nginx
  nginx -- páginas --> ssr
  nginx -- /api --> back
  ssr -- /api, HTTP interno --> back
  back -- JdbcClient, rol web_readonly --> pg
  back -- X-Api-Key, permisos mínimos --> website
  back -- HTTPS --> turnstile
  back -- HTTPS, k-anonimato --> hibp
  ssr -. OTLP .-> otel
  back -. OTLP .-> otel
```

| Contenedor | Tecnología | Responsabilidad | Se publica |
| --- | --- | --- | --- |
| Navegador | Angular 22 hidratado | Interfaz, estado de pantalla | — |
| nginx | nginx | TLS, encabezados de seguridad, compresión, estáticos, íconos en `/img/items/`, reparto entre SSR y API | Sí, el único |
| Servidor del SSR | Node (`server.ts` de Angular) | Render por pedido, wiki prerenderizada, nonce de la CSP | No |
| Back | Spring Boot 4.1, Java 25 | API del contrato, caché, límite de pedidos, registro | No |
| PostgreSQL | El de OpenMU | Vistas `web.ranking_*` para el rol `web_readonly` | No |
| API Website | OpenMU (`/api/website`) | Estado, eventos, alta de cuentas | No |
| `otel-lgtm` | Grafana, Tempo, Loki, Prometheus | Observabilidad (compose de monitoreo que ya existe) | No |

### 3.2 Etapa A (front simulado)

```mermaid
flowchart LR
  browser[Navegador] -- páginas y /api --> ssr[ng serve o servidor Node del SSR]
  ssr -- /api, proxy o MU_API_ORIGIN --> mock[Servidor de mocks :4010<br/>Express + handlers de MSW]
  mock --> content[(web/content<br/>Markdown y YAML)]
  mock --> fixtures[(fixtures y handlers<br/>generados por Orval)]
```

El back, PostgreSQL y OpenMU no existen en esta etapa. El servidor de mocks ocupa el lugar
del back y responde el mismo contrato; pasar a la Etapa B es cambiar `MU_API_ORIGIN`.

---

## 4. C4 · Componentes

### 4.1 Front

```mermaid
flowchart TD
  app[app raíz<br/>rutas y configuración] --> layout[layout<br/>encabezado, pie, barras]
  app --> features[features<br/>una carpeta por ruta]
  features --> widgets[widgets<br/>presentación con dominio]
  layout --> widgets
  features --> da[data-access<br/>cliente generado y stores de raíz]
  layout --> da
  widgets -. solo tipos .-> da
  features --> ui[shared/ui<br/>sistema de diseño Umbra]
  widgets --> ui
  layout --> ui
  ui --> motion[shared/motion<br/>motor de movimiento]
  ui --> util[shared/util<br/>funciones puras]
  da --> core[core<br/>HTTP, errores, SEO, plataforma]
  features --> core
  core --> util
```

Las reglas y su verificación con ESLint están en `02-frontend.md` §1.

### 4.2 Back

```mermaid
flowchart TD
  site[site<br/>apertura, ajustes, descargas]
  status[serverstatus<br/>estado y jugadores]
  ranking[ranking<br/>personajes, guilds, PK]
  events[events<br/>calendario]
  content[content<br/>noticias, páginas, FAQ]
  accounts[accounts<br/>registro]
  gs[gameserver<br/>cliente de la API Website]
  shared[shared<br/>ProblemDetail, tipos de valor, reloj]

  status --> gs
  events --> gs
  accounts --> gs
  site --> status
  ranking --> pg[(vistas web.ranking_*)]
  content --> files[(web/content)]
  gs --> website[API Website de OpenMU]
  accounts --> turnstile[Turnstile]
  accounts --> hibp[HIBP]
  site & status & ranking & events & content & accounts & gs --> shared
```

Cada módulo tiene `domain`, `application` e `infrastructure`. `gameserver` es el único que
conoce la API de OpenMU: el resto ve puertos propios. El detalle está en `03-backend.md`.

---

## 5. Flujo de datos

### 5.1 Etapa A · cargar la portada

```mermaid
sequenceDiagram
  autonumber
  participant B as Navegador
  participant S as SSR (ng serve / Node)
  participant M as Servidor de mocks :4010
  B->>S: GET / (cookie mu_scenario=live)
  S->>M: GET /api/launch, /api/site, /api/server/facts (cookie reenviada)
  M-->>S: JSON del escenario «live»
  S-->>B: HTML renderizado + caché de transferencia
  Note over B: hidrata; no repite /site ni /server/facts
  B->>S: GET /api/launch, /api/server/status
  S->>M: proxy
  M-->>B: hora del servidor y estado en vivo
  Note over B: al entrar en pantalla se cargan noticias, ranking corto y próximo evento
```

### 5.2 Etapa A · crear cuenta

```mermaid
sequenceDiagram
  autonumber
  participant B as Navegador
  participant S as ng serve / Node
  participant M as Servidor de mocks
  B->>B: valida con el esquema Zod generado
  B->>S: POST /api/accounts (Idempotency-Key)
  S->>M: proxy
  alt usuario libre
    M-->>B: 201 AccountCreated
  else usuario «taken…», contraseña «password1», escenario errors
    M-->>B: 409 / 422 / 503 ProblemDetail
  end
  Note over M: el handler guarda en memoria las claves de idempotencia<br/>y los usuarios creados en la sesión
```

### 5.3 Etapa B · cargar la portada

```mermaid
sequenceDiagram
  autonumber
  participant B as Navegador
  participant N as nginx
  participant S as SSR Node
  participant K as Back
  participant W as API Website
  B->>N: GET /
  N->>S: GET /
  S->>K: GET /api/launch, /api/site, /api/server/facts
  K->>W: GET /api/website/status (solo si la caché de 15 s venció)
  W-->>K: jugadores y estado
  K-->>S: JSON + Cache-Control
  S-->>N: HTML con el nonce marcador reemplazado + CSP
  N-->>B: HTML comprimido + encabezados de seguridad
  B->>N: GET /api/launch, /api/server/status
  N->>K: mismo origen
  K-->>B: JSON
```

### 5.4 Etapa B · crear cuenta

```mermaid
sequenceDiagram
  autonumber
  participant B as Navegador
  participant N as nginx
  participant K as Back (accounts)
  participant T as Turnstile
  participant H as HIBP
  participant W as API Website
  B->>N: POST /api/accounts (Idempotency-Key, token de Turnstile)
  N->>K: reenvía
  K->>K: Fetch Metadata y Origin, límite por IP y por usuario, validación
  K->>T: siteverify
  T-->>K: ok
  K->>H: GET /range/{5 primeros del SHA-1}
  H-->>K: sufijos; no aparece
  K->>W: POST /api/website/accounts
  alt creada
    W-->>K: 201
    K-->>B: 201 AccountCreated
  else ya existe
    W-->>K: 409
    K-->>B: 409 login-name-taken + sugerencias
  else no responde
    K-->>B: 503 game-server-unavailable
  end
```

La contraseña pasa por el back en memoria y no se guarda ni se registra. El hash lo hace
OpenMU.

---

## 6. Atributos de calidad

| Atributo | Objetivo | Táctica | Dónde se verifica |
| --- | --- | --- | --- |
| Rendimiento | LCP < 2,5 s (celular, HTTP/2), INP < 200 ms, CLS < 0,05, JS inicial < 170 KB | SSR, hidratación incremental, `@defer`, imágenes AVIF/WebP, animaciones que compone la GPU, caché en el back | Lighthouse CI, `e2e/perf` |
| Seguridad | OWASP ASVS 5.0 nivel 2 | CSP con nonce, Trusted Types, sin sesión, clave de permisos mínimos, rol de solo lectura, cadena de suministro escaneada | `06-seguridad.md`, `web-security.yml`, ZAP |
| Mantenibilidad | Límites que no se rompen sin que falle la CI; duplicación ≤ 2 % | Capas con ESLint, Modulith y ArchUnit; una sola fuente por cosa; código generado desde el contrato | `tools/boundaries.spec.ts`, `ModularityTests`, jscpd, CPD, Sonar |
| Accesibilidad | WCAG 2.2 AA | HTML semántico, CDK, foco visible, movimiento reducido, contraste medido | axe en cada página, `check-contrast.ts`, revisión con teclado |
| Operabilidad | Levantar todo con un comando; ver una traza de punta a punta | Docker, configuración tipada, Actuator, OpenTelemetry, logs estructurados | `runbook.md`, `compose` en la CI |
| Fiabilidad | Si OpenMU cae, el sitio sigue | Último valor bueno en caché, estados de error diseñados, reintentos solo en lecturas | Escenarios `live-offline`, `errors`, `network-down`; pruebas con WireMock |

---

## 7. Mapa de documentos

| Documento | Responde |
| --- | --- |
| `00-vision-general.md` | Qué es y cómo encajan las partes |
| `01-estructura.md` | Dónde va cada archivo |
| `02-frontend.md` | Capas, estado, datos, routing, errores, movimiento, accesibilidad |
| `03-backend.md` | Módulos, puertos, ArchUnit, caché, integración con OpenMU |
| `04-contrato.md` + `openapi.yaml` | La API: operaciones, errores, paginación, caché |
| `05-sistema-de-diseno.md` | Tokens, CSS y componentes de `shared/ui` |
| `06-seguridad.md` | Amenazas, CSP, CSRF, contraseñas, CI de seguridad, ASVS |
| `07-calidad-y-pruebas.md` | Qué se prueba, con qué umbral y cuándo corre |
| `08-convenciones.md` | Nombres, commits, ramas, finales de línea, documentación |
| `adr/` | Por qué se decidió cada cosa (0001 a 0030) |
| `..\briefs\etapa-a\` | Un brief por unidad de la Etapa A |
| `..\briefs\etapa-b\` | Resumen por unidad de la Etapa B |
| `..\briefs\orquestacion.md` | Orden, paralelismo y validación |
