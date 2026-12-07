# MU Dynasty · Reforge · web

La web pública de MU Dynasty · Reforge, un servidor privado de MU Online (Season 6, sin
resets): apertura, información, noticias, ranking, wiki, descargas y registro de
cuentas. Front en Angular 22 con render en el servidor; más adelante, un back en Spring Boot.

![Portada antes de la apertura](docs/images/portada.jpg)

Estado: **Etapa A**, el front completo contra un servidor de mocks.

## Correrlo

> En esta vitrina el portal no se levanta tal cual: faltan el archivo de datos de la wiki y los iconos de
> items, que no se publican.

Con Docker, desde la raíz del repositorio (queda en <http://localhost:8080>):

```sh
docker compose -f web/deploy/compose.mock.yaml up --build
```

Para desarrollar, con Node 24: `cd web/frontend`, `npm ci` y `npm start` (mocks en `:4010`, la
app en `:4200`). Cómo abrirlo desde un celular y cambiar de escenario:
[runbook](docs/runbook.md).

## Arquitectura

```mermaid
flowchart LR
  browser[Navegador] -- páginas y /api --> nginx
  nginx --> ssr[Angular con SSR en Node<br/>CSP con nonce por pedido]
  ssr -- /api --> mock[Servidor de mocks<br/>Express + handlers de MSW]
  mock --> content[(web/content<br/>Markdown y YAML)]
  contract[(web/api/openapi.yaml)] -. genera .-> ssr
  contract -. genera .-> mock
```

El front va por capas, y ESLint corta el build si alguien las saltea:
`features` → `widgets` → `data-access` → `core` → `shared`
([02-frontend.md](docs/architecture/02-frontend.md)). El destino de la Etapa B (back y OpenMU)
está en la [visión general](docs/architecture/00-vision-general.md#3-c4--contenedores).

## Cómo se prueba

Desde `web/frontend/` (la primera vez, `npx playwright install`):

| Comando                             | Qué cuida                                                                                          |
| ----------------------------------- | -------------------------------------------------------------------------------------------------- |
| `npm run verify`                    | Contrato, lint, formato, tipos, contraste, pruebas con cobertura, build, presupuestos y duplicados |
| `npm run e2e` · `e2e:all`           | Recorridos en Chromium · en los cinco navegadores                                                  |
| `npm run e2e:a11y` · `e2e:security` | axe · CSP, Trusted Types y encabezados                                                             |
| `npm run e2e:visual:docker`         | Capturas contra sus referencias, en el contenedor de la CI                                         |
| `npm run e2e:perf` · `lhci`         | Tareas largas y cuadros · Lighthouse (con la máquina libre)                                        |
| `npm run mutation`                  | Stryker sobre `shared/util`, `core` y el dominio de la wiki                                        |

## Cómo está pensado

Las cinco decisiones que más pesan, y por qué.

**1. El contrato manda.** [`openapi.yaml`](api/openapi.yaml) se escribe a mano y de él salen el
cliente, los tipos, los esquemas Zod y los mocks, y una prueba valida cada respuesta simulada.
Así el front se construyó entero sin back, y cuando el back llegue tiene una definición que
cumplir, no un front que adivinar. El costo: cambiar un campo es cambiar el contrato primero
([ADR 0010](docs/adr/0010-contrato-primero.md)).

**2. Los límites los verifica una máquina.** Una feature no puede importar otra, `shared/` no
conoce el dominio y solo `data-access` toca el cliente generado. Son reglas de ESLint con sus
propias pruebas, que fallan si una regla deja de fallar. Lo que en un documento se erosiona, acá
rompe el build ([ADR 0014](docs/adr/0014-capas-del-front-y-widgets.md)).

**3. El estado vive donde corresponde.** Lo del servidor, en `httpResource`; lo que se quiere
compartir (filtros, página, nivel simulado), en la URL; y un store solo para lo que de verdad es
global. Toda vista con datos pasa por los mismos cuatro estados, escritos una sola vez
([ADR 0013](docs/adr/0013-estado-httpresource-url-signalstore.md)).

**4. Seguridad desde el primer día.** CSP estricta con un nonce por pedido y Trusted Types, sin
`unsafe-inline`, sin estilos en línea y con un único lugar que escribe HTML. Cuando algo la
violaba, se cambió el código y no la política; la única excepción, Turnstile, vale solo en el
documento de `/registro` ([ADR 0021](docs/adr/0021-csp-con-nonce-y-trusted-types.md),
[0035](docs/adr/0035-registro-con-documento-propio.md)).

**5. El peso y el movimiento tienen presupuesto.** Render en el servidor, wiki prerenderizada,
hidratación incremental y animaciones que compone la GPU. El tamaño inicial, cada trozo, el CLS,
la accesibilidad, la cobertura, la mutación y la duplicación tienen un número que rompe el build.
Esos números obligaron a decisiones concretas, como no importar el barril de componentes donde
pesa ([ADR 0016](docs/adr/0016-un-solo-motor-de-movimiento-en-css.md),
[0032](docs/adr/0032-bundle-inicial-sin-barril.md)).

## Dónde está cada cosa

| Carpeta                                                        | Contenido                                 |
| -------------------------------------------------------------- | ----------------------------------------- |
| [`api/`](api/README.md)                                        | El contrato y sus reglas de lint          |
| [`content/`](content/README.md)                                | Noticias, páginas y preguntas frecuentes  |
| [`frontend/`](frontend/README.md)                              | La aplicación, los mocks y las pruebas    |
| [`deploy/`](deploy/README.md)                                  | Despliegue                                |
| [`docs/architecture/`](docs/architecture/00-vision-general.md) | Arquitectura                              |
| [`docs/design-system.md`](docs/design-system.md)               | Sistema de diseño                         |
| [`docs/runbook.md`](docs/runbook.md)                           | Operación: compose, logs, escenarios, CSP |
| [`docs/security/`](docs/security/threat-model.md)              | Modelo de amenazas, ASVS y ZAP            |

## Decisiones

Cada una abre con «En dos frases». Las de arquitectura y producto; el resto, en el
[índice](docs/adr/index.md).

| ADR                                                                       | Decisión                                                                                            |
| ------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------- |
| [0001](docs/adr/0001-codigo-en-web-dentro-del-repo.md)                    | Código en `web/` dentro del repositorio del proyecto                                                |
| [0002](docs/adr/0002-logo-alas-elficas-svg-en-linea.md)                   | Logo «Alas Élficas» como SVG en línea                                                               |
| [0003](docs/adr/0003-entrada-animada-del-hero.md)                         | Entrada animada del hero en lugar del video del logo                                                |
| [0004](docs/adr/0004-cuentas-por-la-api-del-juego.md)                     | Las cuentas se crean por la API del juego, nunca escribiendo en su base                             |
| [0006](docs/adr/0006-todo-en-docker.md)                                   | Todo corre en Docker; dominio y hosting se deciden después                                          |
| [0008](docs/adr/0008-subtitulo-reforge.md)                                | Subtítulo «Reforge»                                                                                 |
| [0009](docs/adr/0009-launcher-proyecto-aparte.md)                         | El launcher es un proyecto aparte; la web solo expone el manifiesto                                 |
| [0010](docs/adr/0010-contrato-primero.md)                                 | Contrato primero: OpenAPI 3.1 escrito a mano, cliente generado con Orval y prueba de contrato       |
| [0011](docs/adr/0011-servidor-de-mocks-en-node.md)                        | Servidor de mocks en Node con handlers de MSW, en lugar de un service worker                        |
| [0012](docs/adr/0012-angular-22-zoneless-signals.md)                      | Angular 22 sin zone.js, standalone, signals y Signal Forms                                          |
| [0013](docs/adr/0013-estado-httpresource-url-signalstore.md)              | Estado: `httpResource` primero, después la URL, y SignalStore solo donde hace falta                 |
| [0014](docs/adr/0014-capas-del-front-y-widgets.md)                        | Capas del front con límites verificados por ESLint, y una capa `widgets`                            |
| [0015](docs/adr/0015-render-por-pedido-y-prerender-de-la-wiki.md)         | Render por pedido en el servidor y prerender solo de la wiki; PWA diferida                          |
| [0016](docs/adr/0016-un-solo-motor-de-movimiento-en-css.md)               | Un solo motor de movimiento en CSS; se descarta el canvas en un worker                              |
| [0017](docs/adr/0017-css-propio-por-capas-con-tokens.md)                  | CSS propio por capas con tokens de Style Dictionary; CDK solo para accesibilidad                    |
| [0018](docs/adr/0018-monolito-modular-hexagonal.md)                       | Back como monolito modular (Spring Modulith) con hexágono por módulo                                |
| [0019](docs/adr/0019-jdbcclient-sobre-vistas-de-solo-lectura.md)          | `JdbcClient` sobre vistas de solo lectura; sin JPA y sin escribir en ninguna base                   |
| [0020](docs/adr/0020-cache-en-proceso-con-caffeine.md)                    | Caché en proceso con Caffeine y último valor bueno ante fallas                                      |
| [0021](docs/adr/0021-csp-con-nonce-y-trusted-types.md)                    | CSP estricta con nonce por pedido y Trusted Types                                                   |
| [0022](docs/adr/0022-integracion-por-la-api-website-de-openmu.md)         | Integración con el juego por la API Website de OpenMU con una clave de permisos mínimos             |
| [0023](docs/adr/0023-sin-sesion-csrf-con-fetch-metadata.md)               | Sin sesión en la primera versión: CSRF con Fetch Metadata y verificación de `Origin`                |
| [0024](docs/adr/0024-contrasenas-nist-y-hibp.md)                          | Contraseñas: NIST SP 800-63B rev. 4 adaptado al límite de 20 caracteres del juego, más HIBP         |
| [0025](docs/adr/0025-sin-nx.md)                                           | Sin Nx: Angular CLI y Gradle, cada uno con su herramienta nativa                                    |
| [0026](docs/adr/0026-estrategia-de-pruebas.md)                            | Estrategia de pruebas: pirámide, mutación en el dominio y umbrales que rompen la CI                 |
| [0027](docs/adr/0027-wiki-con-datos-estaticos-y-dominio-puro.md)          | La wiki usa datos estáticos versionados y un dominio en TypeScript puro con pruebas de equivalencia |
| [0028](docs/adr/0028-markdown-saneado-en-el-servidor.md)                  | El Markdown se convierte y se sanea en el servidor                                                  |
| [0029](docs/adr/0029-un-solo-idioma-con-marcas-i18n.md)                   | Un solo idioma (es-AR), con marcas `i18n` desde el primer día                                       |
| [0030](docs/adr/0030-busqueda-global-con-minisearch.md)                   | Búsqueda global con un índice de MiniSearch armado en el build                                      |
| [0031](docs/adr/0031-core-usa-shared-motion.md)                           | `core` puede usar `shared/motion` para observar media queries                                       |
| [0032](docs/adr/0032-bundle-inicial-sin-barril.md)                        | Lo que llega al bundle inicial no importa el barril de `shared/ui`                                  |
| [0033](docs/adr/0033-precarga-por-intencion.md)                           | La cáscara y el hero precargan por intención                                                        |
| [0034](docs/adr/0034-lcp-con-http2.md)                                    | El LCP se mide con HTTP/2 y su límite es 2,5 s                                                      |
| [0035](docs/adr/0035-registro-con-documento-propio.md)                    | `/registro` se sirve siempre con su propio documento                                                |
| [0036](docs/adr/0036-presupuestos-y-mutacion-con-herramientas-propias.md) | Presupuesto de los trozos y mutación con un guion propio                                            |

## Reportar un problema de seguridad

Escribí a la dirección de [`security.txt`](frontend/public/.well-known/security.txt)
(pendiente del dominio) con la ruta, los pasos y el efecto que viste. No se persigue la
investigación de buena fe y no hay recompensas en dinero.
