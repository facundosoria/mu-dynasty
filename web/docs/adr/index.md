# Índice de ADR

Decisiones de arquitectura en formato MADR. Cada una abre con «En dos frases»: lo que se
diría en una entrevista. Un ADR no se edita para cambiar la decisión: se escribe otro que lo
reemplaza.

| N.º | Decisión | Estado | Capa |
| --- | --- | --- | --- |
| [0001](0001-codigo-en-web-dentro-del-repo.md) | Código en `web/` dentro del repositorio del proyecto | Aceptada | Repositorio |
| [0002](0002-logo-alas-elficas-svg-en-linea.md) | Logo «Alas Élficas» como SVG en línea | Aceptada | Diseño |
| [0003](0003-entrada-animada-del-hero.md) | Entrada animada del hero en lugar del video del logo | Aceptada | Diseño |
| [0004](0004-cuentas-por-la-api-del-juego.md) | Las cuentas se crean por la API del juego, nunca escribiendo en su base | Aceptada | Back |
| [0006](0006-todo-en-docker.md) | Todo corre en Docker; dominio y hosting se deciden después | Aceptada | Entrega |
| [0008](0008-subtitulo-reforge.md) | Subtítulo «Reforge» | Aceptada | Producto |
| [0009](0009-launcher-proyecto-aparte.md) | El launcher es un proyecto aparte; la web solo expone el manifiesto | Aceptada | Producto |
| [0010](0010-contrato-primero.md) | Contrato primero: OpenAPI 3.1 escrito a mano, cliente generado con Orval y prueba de contrato | Aceptada | Contrato |
| [0011](0011-servidor-de-mocks-en-node.md) | Servidor de mocks en Node con handlers de MSW, en lugar de un service worker | Aceptada | Front |
| [0012](0012-angular-22-zoneless-signals.md) | Angular 22 sin zone.js, standalone, signals y Signal Forms | Aceptada | Front |
| [0013](0013-estado-httpresource-url-signalstore.md) | Estado: `httpResource` primero, después la URL, y SignalStore solo donde hace falta | Aceptada | Front |
| [0014](0014-capas-del-front-y-widgets.md) | Capas del front con límites verificados por ESLint, y una capa `widgets` | Aceptada | Front |
| [0015](0015-render-por-pedido-y-prerender-de-la-wiki.md) | Render por pedido en el servidor y prerender solo de la wiki; PWA diferida | Aceptada | Front |
| [0016](0016-un-solo-motor-de-movimiento-en-css.md) | Un solo motor de movimiento en CSS; se descarta el canvas en un worker | Aceptada | Front |
| [0017](0017-css-propio-por-capas-con-tokens.md) | CSS propio por capas con tokens de Style Dictionary; CDK solo para accesibilidad | Aceptada | Diseño |
| [0018](0018-monolito-modular-hexagonal.md) | Back como monolito modular (Spring Modulith) con hexágono por módulo | Aceptada | Back |
| [0019](0019-jdbcclient-sobre-vistas-de-solo-lectura.md) | `JdbcClient` sobre vistas de solo lectura; sin JPA y sin escribir en ninguna base | Aceptada | Back |
| [0020](0020-cache-en-proceso-con-caffeine.md) | Caché en proceso con Caffeine y último valor bueno ante fallas | Aceptada | Back |
| [0021](0021-csp-con-nonce-y-trusted-types.md) | CSP estricta con nonce por pedido y Trusted Types | Aceptada | Seguridad |
| [0022](0022-integracion-por-la-api-website-de-openmu.md) | Integración con el juego por la API Website de OpenMU con una clave de permisos mínimos | Aceptada; pendiente de que el usuario cree la clave | Seguridad |
| [0023](0023-sin-sesion-csrf-con-fetch-metadata.md) | Sin sesión en la primera versión: CSRF con Fetch Metadata y verificación de `Origin` | Aceptada | Seguridad |
| [0024](0024-contrasenas-nist-y-hibp.md) | Contraseñas: NIST SP 800-63B rev. 4 adaptado al límite de 20 caracteres del juego, más HIBP | Aceptada; mínimo de 4 decidido por el usuario | Seguridad |
| [0025](0025-sin-nx.md) | Sin Nx: Angular CLI y Gradle, cada uno con su herramienta nativa | Aceptada | Repositorio |
| [0026](0026-estrategia-de-pruebas.md) | Estrategia de pruebas: pirámide, mutación en el dominio y umbrales que rompen la CI | Aceptada | Calidad |
| [0027](0027-wiki-con-datos-estaticos-y-dominio-puro.md) | La wiki usa datos estáticos versionados y un dominio en TypeScript puro con pruebas de equivalencia | Aceptada | Front |
| [0028](0028-markdown-saneado-en-el-servidor.md) | El Markdown se convierte y se sanea en el servidor | Aceptada | Seguridad |
| [0029](0029-un-solo-idioma-con-marcas-i18n.md) | Un solo idioma (es-AR), con marcas `i18n` desde el primer día | Aceptada | Front |
| [0030](0030-busqueda-global-con-minisearch.md) | Búsqueda global con un índice de MiniSearch armado en el build | Aceptada | Front |
| [0031](0031-core-usa-shared-motion.md) | `core` puede usar `shared/motion` para observar media queries | Aceptada | Front |
| [0032](0032-bundle-inicial-sin-barril.md) | Lo que llega al bundle inicial no importa el barril de `shared/ui` | Aceptada | Front |
| [0033](0033-precarga-por-intencion.md) | La cáscara y el hero precargan por intención | Aceptada | Front |
| [0034](0034-lcp-con-http2.md) | El LCP se mide con HTTP/2 y su límite es 2,5 s | Aceptada | Calidad |
| [0035](0035-registro-con-documento-propio.md) | `/registro` se sirve siempre con su propio documento | Aceptada | Seguridad |
| [0036](0036-presupuestos-y-mutacion-con-herramientas-propias.md) | Presupuesto de los trozos y mutación con un guion propio | Aceptada | Calidad |

Las decisiones 0001 a 0009 son las D1 a D9 del plan. De la 0010 en adelante son las de
arquitectura; las que cambian algo del plan lo dicen en «Origen».
