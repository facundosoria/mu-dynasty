# 01 · Estructura del repositorio

Árbol exacto de `web/` y qué va en cada carpeta. Es la referencia de todos los briefs: un
worker no crea carpetas de primer o segundo nivel que no figuren acá.

## 1. Ubicación

Todo el código vive en `<repo>\web\` (ADR 0001). Hay una sola excepción: los
workflows de GitHub Actions. GitHub solo lee `.github/workflows/` en la **raíz del
repositorio**, así que van en `<repo>\.github\workflows\web-*.yml`, con filtro
de rutas `web/**`. El plan original los ponía en `web/.github/`, donde nunca se ejecutarían.

## 2. Árbol de primer nivel

```text
ProyectoMuOnline/
├── .github/workflows/
│   ├── web-ci.yml              # calidad: lint, tipos, pruebas, build, duplicados, e2e
│   ├── web-security.yml        # CodeQL, Semgrep, OSV-Scanner, Gitleaks, SBOM, Trivy
│   └── web-release.yml         # imagen, firma con cosign y atestación (solo a pedido)
└── web/
    ├── README.md               # portada del proyecto para un entrevistador
    ├── .editorconfig
    ├── .gitattributes          # CRLF en lo propio, LF donde se indica (ver 08)
    ├── .gitignore
    ├── renovate.json
    ├── .gitleaks.toml
    ├── .semgrep/               # reglas propias de Semgrep
    ├── api/                    # el contrato: fuente de verdad del mock y del back
    ├── content/                # noticias y páginas en Markdown, FAQ en YAML
    ├── docs/                   # arquitectura, ADR, seguridad, guía de operación
    ├── frontend/               # Angular 22
    ├── backend/                # Spring Boot 4.1 (se crea en la Etapa B, unidad W1b)
    └── deploy/                 # compose, nginx, variables de ejemplo
```

## 3. `web/api/`

```text
api/
├── openapi.yaml                # OpenAPI 3.1, escrito a mano (contrato primero)
├── .spectral.yaml              # reglas de lint del contrato
└── README.md                   # cómo se cambia el contrato y cómo se versiona
```

Nada de lo que hay acá se genera. De `openapi.yaml` salen el cliente de Angular, los
handlers del mock y, en la Etapa B, la prueba de contrato del back.

## 4. `web/content/`

```text
content/
├── README.md                   # formato del encabezado y sintaxis admitida
├── noticias/
│   └── 2026-12-01-anunciamos-la-gran-apertura.md   # <fecha>-<slug>.md
├── paginas/
│   ├── sistema.md              # lo propio del servidor (Información #sistema)
│   ├── reglas.md
│   ├── terminos.md
│   └── privacidad.md
└── faq.yaml                    # preguntas frecuentes (id, pregunta, respuesta, destacada)
```

Es la única fuente del contenido editorial. En la Etapa A lo lee el servidor de mocks; en la
Etapa B, el módulo `content` del back. Nadie copia estos textos a fixtures ni a plantillas.

## 5. `web/docs/`

```text
docs/
├── architecture/               # copia versionada de arquitectura\00 a 08
├── adr/                        # ADR en formato MADR: 0001-…md, e index.md
├── security/
│   ├── threat-model.md         # STRIDE por flujo (sale de 06-seguridad.md)
│   └── asvs.md                 # estado de cada requisito de ASVS 5.0 L2
├── design-system.md            # sale de 05-sistema-de-diseno.md
└── runbook.md                  # levantar, depurar, desplegar
```

La unidad W1 copia a `docs/` los documentos de
`<carpeta-local>` tal cual están. A partir de ahí la
copia del repo es la que se mantiene.

## 6. `web/frontend/`

```text
frontend/
├── angular.json
├── package.json
├── package-lock.json
├── tsconfig.json               # strict, strictTemplates, noUncheckedIndexedAccess
├── tsconfig.app.json
├── tsconfig.spec.json
├── tsconfig.tools.json         # para mocks/, scripts/ y e2e/ (Node)
├── eslint.config.js            # incluye las reglas de límites de 02-frontend.md
├── .prettierrc.json
├── .browserslistrc
├── .jscpd.json                 # umbral de duplicación 2 %
├── orval.config.ts
├── style-dictionary.config.mjs
├── playwright.config.ts
├── stryker.config.mjs
├── lighthouserc.json
├── tools/                      # pruebas de las reglas de límites (boundaries.spec.ts)
├── tokens/                     # fuente de los tokens de diseño (formato DTCG)
│   ├── color.tokens.json
│   ├── typography.tokens.json
│   ├── space.tokens.json
│   ├── shape.tokens.json
│   ├── motion.tokens.json
│   └── layer.tokens.json
├── mocks/                      # servidor de mocks de la Etapa A (Node, no va al bundle)
│   ├── server.ts               # arranque: express + handlers de MSW en /api
│   ├── scenarios/              # un archivo por escenario; cada uno exporta handlers
│   ├── handlers/               # handlers escritos a mano (estado, paginación, registro)
│   ├── fixtures/               # datos de ejemplo tipados con los modelos generados
│   ├── content.ts              # lee web/content y arma noticias, páginas y FAQ
│   └── generated/              # handlers y fakers de Orval (no se versiona)
├── art-src/                    # arte fuente propio (hero); de acá salen los AVIF y WebP
├── scripts/                    # utilidades de build en Node (TypeScript)
│   ├── sync-wiki-data.ts       # copia docs/wiki/data/wiki-data.json a public/wiki/
│   ├── copy-fonts.ts           # copia los woff2 del subset latino a public/fonts/
│   ├── build-hero-art.ts       # convierte art-src/hero a AVIF y WebP (unidad W4a)
│   ├── gen-nonce-placeholder.ts   # marcador del nonce de la CSP, uno por build (W1c)
│   ├── build-search-index.ts   # arma el índice de MiniSearch (unidad W6)
│   └── check-contrast.ts       # mide el contraste de los pares de tokens (unidad W2a)
├── e2e/                        # Playwright
│   ├── fixtures/               # fixture `scenario`, fixture `axe`
│   ├── smoke/
│   ├── pages/                  # un spec por página
│   ├── a11y/
│   ├── visual/                 # capturas de referencia
│   ├── security/               # CSP y encabezados (unidad W1c)
│   └── perf/                   # tareas largas, CLS, presupuesto
├── public/                     # estáticos servidos tal cual
│   ├── fonts/                  # woff2 con subset latino
│   ├── img/                    # arte del hero (AVIF y WebP) y texturas
│   ├── icons/                  # íconos de la app y favicon
│   ├── wiki/wiki-data.json     # copiado por sync-wiki-data.ts (no se versiona acá)
│   ├── manifest.webmanifest
│   ├── robots.txt
│   └── .well-known/security.txt
└── src/
    ├── index.html
    ├── main.ts
    ├── main.server.ts
    ├── server.ts               # servidor Node del SSR: estáticos y políticas de respuesta
    ├── server/                 # csp.ts (nonce y política), encabezados, /csp-report
    ├── testing/                # fábricas de datos de prueba (factories/); no va al bundle
    ├── styles/                 # CSS global, por capas (ver 05)
    │   ├── main.css            # declara el orden de @layer e importa el resto
    │   ├── tokens.generated.css   # salida de Style Dictionary (no se versiona)
    │   ├── reset.css
    │   ├── base.css            # tipografía, enlaces, foco
    │   ├── fonts.css           # @font-face
    │   ├── motion.css          # keyframes y utilidades de movimiento
    │   └── utilities.css
    └── app/
        ├── app.ts
        ├── app.html
        ├── app.config.ts
        ├── app.config.server.ts
        ├── app.routes.ts
        ├── app.routes.server.ts   # modo de render por ruta
        ├── core/               # transversal: config, HTTP, errores, SEO, plataforma
        │   ├── config/         # tokens de inyección y configuración de arranque
        │   ├── http/           # interceptores y ProblemDetail
        │   ├── errors/         # ErrorHandler global
        │   ├── seo/            # títulos, meta y datos estructurados
        │   ├── platform/       # almacenamiento, reloj, conexión, portapapeles
        │   ├── preferences/    # PreferencesStore (aviso cerrado, reducir animaciones)
        │   └── index.ts
        ├── shared/
        │   ├── ui/             # sistema de diseño Umbra: un componente por carpeta
        │   ├── motion/         # motor de movimiento: directivas, MotionService y lo que usa un reloj
        │   └── util/           # funciones puras (fechas, números, slug, tipos)
        ├── data-access/
        │   ├── generated/      # cliente y modelos de Orval (no se versiona)
        │   ├── models.ts       # reexporta los tipos generados: única puerta a los modelos
        │   ├── launch/         # LaunchStore: fase, reloj del servidor, cuenta regresiva
        │   ├── site/           # ajustes del sitio: enlaces, aviso, flags
        │   ├── server/         # estado, datos clave, info
        │   ├── news/
        │   ├── ranking/
        │   ├── events/
        │   ├── content/        # páginas y FAQ
        │   ├── downloads/
        │   ├── accounts/
        │   └── wiki/           # carga y tipa wiki-data.json
        ├── widgets/            # piezas con dominio que usan dos o más features o el layout
        │   ├── launch/         # fecha y cuenta regresiva de la apertura (`initial.ts`: lo de la cáscara)
        │   ├── server/         # franja de datos clave, píldora de estado
        │   ├── news/           # tarjeta de noticia
        │   ├── ranking/        # fila y tabla corta de ranking, insignia de clase
        │   ├── events/         # próximo evento con cuenta regresiva
        │   ├── content/        # lista de preguntas frecuentes
        │   ├── community/      # botones y banda de comunidad
        │   └── wiki/           # ícono de item, enlace a item
        ├── layout/             # la cáscara del sitio
        │   ├── shell/          # componente raíz de página: aviso, encabezado, main, pie
        │   ├── header/
        │   ├── footer/
        │   ├── announcement-bar/
        │   ├── bottom-bar/
        │   ├── mobile-drawer/
        │   └── index.ts
        ├── features/
        │   ├── home/
        │   ├── information/
        │   ├── news/
        │   ├── ranking/
        │   ├── downloads/
        │   ├── register/
        │   ├── sign-in/
        │   ├── legal/
        │   ├── wiki/
        │   │   ├── domain/     # fórmulas en TypeScript puro (unidad W5a)
        │   │   ├── catalog/  item/  sets/  ancient/  refinement/
        │   │   └── wiki.routes.ts
        │   ├── search/         # paleta Ctrl+K (unidad W6)
        │   ├── not-found/
        │   └── kit/            # /_kit, solo en desarrollo
        └── dev/                # panel de escenarios; no entra al build de producción
```

### Qué va en cada capa del front

| Carpeta | Contiene | No contiene |
| --- | --- | --- |
| `core/` | Lo que existe una vez por aplicación: configuración, interceptores, manejo global de errores, SEO, acceso a APIs del navegador detrás de un servicio | Componentes visuales, lógica de una página |
| `shared/ui/` | Componentes y directivas sin dominio: reciben datos por `input()` y avisan por `output()` | HTTP, stores, tipos generados de la API, textos del dominio |
| `shared/motion/` | El motor de movimiento | Animaciones propias de una página |
| `shared/util/` | Funciones puras con pruebas | Clases con estado, cualquier cosa de Angular |
| `data-access/` | El cliente generado, los modelos y el estado de servidor que comparten varias pantallas | Componentes, estado de interfaz de una página |
| `widgets/` | Componentes de presentación **con dominio** que usan dos o más features, o el layout | HTTP directo; lo que usa una sola feature (eso queda en la feature) |
| `layout/` | La cáscara: encabezado, pie, barras, cajón | Contenido de páginas |
| `features/` | Una carpeta por ruta, con sus componentes, su store de interfaz y su `*.routes.ts` | Imports de otra feature |
| `dev/` | Herramientas de desarrollo | Nada que deba llegar a producción |

### Forma de una carpeta de feature

```text
features/ranking/
├── ranking.routes.ts           # export const RANKING_ROUTES
├── ranking.page.ts             # componente de página (enrutado)
├── ranking.page.html
├── ranking.page.css
├── ranking.page.spec.ts
├── ranking.store.ts            # estado de interfaz (SignalStore), si hace falta
├── ranking.store.spec.ts
└── components/                 # componentes que solo usa esta feature
    └── ranking-podium/
```

### Forma de una carpeta de componente

```text
shared/ui/button/
├── button.ts                   # sin sufijo «.component» (guía de estilo de Angular actual)
├── button.html                 # solo si la plantilla pasa de 15 líneas
├── button.css
├── button.spec.ts
└── index.ts                    # export { Button } from './button';
```

## 7. `web/backend/` (Etapa B)

```text
backend/
├── build.gradle.kts
├── settings.gradle.kts
├── gradle/libs.versions.toml   # catálogo de versiones
├── gradlew  gradlew.bat
├── config/                     # checkstyle, reglas de error-prone, supresiones de OWASP
└── src/
    ├── main/
    │   ├── java/com/mudynasty/web/
    │   │   ├── WebApplication.java
    │   │   ├── shared/         # módulo abierto: ProblemDetail, tipos de valor, reloj
    │   │   ├── site/           # ajustes del sitio, apertura, descargas
    │   │   ├── serverstatus/   # estado y jugadores en línea (MuControl)
    │   │   ├── ranking/        # vistas SQL de solo lectura
    │   │   ├── events/         # calendario de eventos
    │   │   ├── content/        # noticias, páginas y FAQ desde web/content
    │   │   ├── accounts/       # registro (MuControl)
    │   │   └── gameserver/     # cliente de MuControl: el único que conoce su API
    │   └── resources/
    │       ├── application.yaml
    │       └── db/views/       # scripts SQL versionados de las vistas web_ranking_*
    └── test/java/com/mudynasty/web/
        ├── architecture/       # ModularityTests, ArchitectureRulesTest, ContractTest
        └── <módulo>/           # pruebas del módulo, con la misma estructura
```

Cada módulo tiene la misma forma interna:

```text
ranking/
├── package-info.java           # @ApplicationModule y la descripción del módulo
├── RankingApi.java             # puerto de entrada público (interfaz), si otro módulo lo usa
├── domain/                     # modelo y reglas; sin Spring
├── application/                # casos de uso y puertos de salida (interfaces)
└── infrastructure/
    ├── web/                    # controladores y DTO
    └── persistence/ | client/ | cache/   # adaptadores de salida
```

El detalle está en `03-backend.md`.

## 8. `web/deploy/`

```text
deploy/
├── compose.mock.yaml           # Etapa A: front con SSR + servidor de mocks
├── compose.yaml                # Etapa B: nginx + front + back, redes separadas
├── compose.prod.yaml           # Fase 8: TLS, secretos, límites
├── ci/gate.py                  # decide si los informes de seguridad frenan la CI
├── smoke.ps1                   # levanta el compose y comprueba salud y encabezados
├── nginx/
│   ├── nginx.conf
│   ├── snippets/security-headers.conf
│   └── snippets/compression.conf
├── docker/
│   ├── frontend.Dockerfile     # multi-stage, usuario sin root
│   ├── nginx.Dockerfile        # nginx sin privilegios, con los parches de Alpine
│   ├── mock.Dockerfile
│   └── backend.Dockerfile      # Etapa B
└── .env.example
```

## 9. Qué se versiona y qué no

| Se versiona | No se versiona (`.gitignore`) |
| --- | --- |
| Código, contrato, contenido, tokens, documentos | `node_modules/`, `dist/`, `.angular/`, `build/`, `.gradle/` |
| `package-lock.json`, `gradle/libs.versions.toml` | `src/app/data-access/generated/`, `mocks/generated/` |
| Capturas de referencia de `e2e/visual/` | `src/styles/tokens.generated.css`, `src/app/shared/ui/tokens.generated.ts` |
| Arte final propio o con licencia | `public/wiki/wiki-data.json` (copia; el original está en `docs/wiki/data/`) |
| `.env.example` | `.env`, informes de pruebas, `playwright-report/`, `reports/` |
| | Arte de referencia de terceros (`public/img/_placeholder/`) |

Lo generado no se versiona a propósito: se regenera en `prestart`, `prebuild` y `pretest`,
así nunca queda desfasado del contrato ni de los tokens y nadie lo edita a mano.

## 10. Lo que no cambia fuera de `web/`

- `docs/wiki/Build-WikiData.ps1` y `docs/wiki/data/wiki-data.json` siguen donde están; el
  front los copia en el build.
- Los íconos de items siguen en `OpenMU/src/Web/ItemEditor/wwwroot/img/items/`; nginx los
  publica en `/img/items/`.
- `OpenMU/` y `MuMain/` no se tocan en la Etapa A. Los cambios en MuControl de la Etapa B se
  coordinan aparte (ADR 0022).
