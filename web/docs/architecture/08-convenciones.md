# 08 · Convenciones

Reglas de nombres, estilo, commits, ramas, finales de línea y documentación. Lo que un
linter puede verificar, lo verifica un linter; este documento cubre eso y lo que queda para
el validador.

---

## 1. Idioma

| Qué | Idioma |
| --- | --- |
| Código, identificadores, comentarios de código, nombres de archivos de código | Inglés |
| Mensajes de commit, nombres de ramas | Inglés (el prefijo `tema/` es la convención del repo) |
| Documentos (`docs/`, README, ADR), briefs e informes | Español |
| Textos de la interfaz, contenido de `web/content/`, mensajes de la API | Español rioplatense, con voseo |
| Rutas del sitio | Español (`/noticias`, `/descargas`) |
| Rutas y propiedades de la API | Inglés |

Términos del juego en inglés tal como los usa la comunidad: *excellent*, *ancient*, *tier*,
*drop*, *guild*, *master level*.

---

## 2. Nombres

### 2.1 Front

| Cosa | Convención | Ejemplo |
| --- | --- | --- |
| Carpetas y archivos | `kebab-case` | `news-card/` |
| Componente | Sin sufijo `.component`; clase sin sufijo `Component` | `button.ts` → `Button` |
| Página enrutada | `*.page.ts`; clase con sufijo `Page` | `ranking.page.ts` → `RankingPage` |
| Store | `*.store.ts`; sufijo `Store` | `launch.store.ts` → `LaunchStore` |
| Rutas | `*.routes.ts`, con `export default` | `news.routes.ts` |
| Directiva | Archivo con el nombre; selector `mu` + `camelCase` | `muParallaxScene` |
| Servicio | Sufijo `Service` solo si es un servicio de infraestructura | `StorageService` |
| Interceptor, guard | `*.interceptor.ts`, `*.guard.ts`; funciones | `problemInterceptor` |
| Token de inyección | `SCREAMING_SNAKE_CASE` | `API_BASE_URL` |
| Selector de componente | `mu-` + `kebab-case` | `mu-async-view` |
| Clase CSS | `mu-` + `kebab-case`; estados `is-` | `.mu-cut-corner`, `.is-loading` |
| Propiedad CSS | `--mu-` para tokens; sin prefijo para las locales de un componente | `--mu-color-text-muted`, `--cut` |
| Prueba | Junto al archivo, `*.spec.ts` | `button.spec.ts` |
| Tipos e interfaces | `PascalCase`, sin prefijo `I` | `ViewState<T>` |
| Constantes de módulo | `SCREAMING_SNAKE_CASE` | `MAX_LEVEL` |
| Señales | Sustantivo, sin sufijo `$` ni `Signal` | `remaining`, `isOnline` |
| Booleanos | `is`, `has`, `can`, `should` | `isOnline` |
| Manejadores | Verbo de lo que hacen, no `handleX` ni `onX` | `dismiss()`, `selectTab()` |

### 2.2 Back

| Cosa | Convención | Ejemplo |
| --- | --- | --- |
| Paquete raíz | `com.mudynasty.web` | |
| Módulo | Un paquete en minúsculas, una palabra | `com.mudynasty.web.serverstatus` |
| Capas del módulo | `domain`, `application`, `infrastructure.web`, `infrastructure.persistence`, `infrastructure.client`, `infrastructure.cache` | |
| Caso de uso (puerto de entrada) | Sufijo `UseCase`; verbo + sustantivo | `ListCharacterRankingUseCase` |
| Puerto de salida | Sufijo `Port` | `CharacterRankingPort` |
| Adaptador | Tecnología + puerto | `JdbcCharacterRankingAdapter` |
| DTO de la API | `record` con sufijo `Request` o `Response` | `CreateAccountRequest` |
| Controlador | Sufijo `Controller` | `RankingController` |
| Tipo de valor | `record` sin sufijo | `LoginName`, `CharacterName` |
| Excepción de dominio | Sufijo `Exception`, una por caso | `LoginNameTakenException` |
| Configuración | `…Properties` con `@ConfigurationProperties` | `LaunchProperties` |
| Prueba | Sufijo `Test`; de integración, `IT` | `LoginNameTest`, `JdbcCharacterRankingAdapterIT` |
| Vista SQL | `web.ranking_<qué>` | `web.ranking_characters` |
| Script SQL | `V<n>__<descripción>.sql` | `V1__ranking_views.sql` |

### 2.3 Contrato

Ver `04-contrato.md` §2. Los nombres del cliente generado salen de `operationId`: no se
renombran en el front.

---

## 3. TypeScript

- `strict`, `strictTemplates`, `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes`,
  `noImplicitOverride`, `noPropertyAccessFromIndexSignature`.
- Sin `any`. `unknown` y una guarda de tipo cuando el tipo no se conoce.
- Sin aserciones `as` salvo `as const` y en fábricas de prueba. Sin `!`.
- Todo `readonly` por defecto: propiedades, arreglos (`readonly T[]`) y parámetros de objeto.
- Estados alternativos con uniones discriminadas (`ViewState<T>`), y `switch` exhaustivo.
- **Sin `enum` de TypeScript:** uniones de literales (`'primary' | 'outline'`). Si hace
  falta la lista en ejecución, `as const` y el tipo derivado.
- Sin clases «Utils», «Helper» ni «Manager». Una función pura por archivo temático en
  `shared/util/<tema>/`.
- Sin `export default`, salvo en `*.routes.ts` y en archivos de configuración.
- `import type` para tipos.
- Sin barriles intermedios: un `index.ts` por capa o por dominio (ver `02-frontend.md` §1).
- Funciones de menos de 30 líneas y menos de cuatro parámetros; con más, un objeto.
- Sin números ni textos mágicos: constante con nombre, token o configuración.
- Los errores no se tragan: un `catch` registra, traduce o vuelve a lanzar.

---

## 4. Angular

- Standalone, sin `NgModule`. Sin zone.js.
- `input()`, `output()`, `model()`, `viewChild()`; no los decoradores.
- `inject()`; no inyección por constructor.
- Estado con `signal`, `computed` y `linkedSignal`. `effect` solo para sincronizar con algo
  de afuera de Angular (DOM, almacenamiento), nunca para copiar una señal en otra.
- Control de flujo nuevo: `@if`, `@for` con `track` por identidad, `@switch`, `@defer`.
- Sin `ngClass` ni `ngStyle`: `[class.is-x]` y `[style.--prop]`.
- **Sin lógica en plantillas:** nada de llamadas a métodos, ternarios anidados ni cuentas.
  Lo que la plantilla necesita es un `computed`.
- Sin estilos en línea en plantillas.
- Sin `subscribe()` en componentes. Si hay un flujo, `toSignal`.
- Sin acceso a `window`, `document` ni almacenamiento fuera de `core/platform` y
  `shared/motion` (rompe el SSR).
- Sin `[innerHTML]` fuera de `mu-rich-text`.
- Plantilla en archivo aparte si pasa de 15 líneas; estilos siempre en archivo aparte.
- Un componente por archivo. Un componente de más de 150 líneas de TypeScript se divide.
- Los componentes de `shared/ui` y `widgets` no inyectan stores ni el `Router`
  (excepción: `RichText`).
- Textos con `i18n` y `$localize` (`02-frontend.md` §9).

---

## 5. CSS

- Todo valor sale de un token (`05-sistema-de-diseno.md` §1). Sin colores, tamaños de
  fuente ni duraciones literales.
- Cada archivo de componente envuelve sus reglas en `@layer components`.
- Anidamiento nativo, dos niveles como máximo.
- Propiedades lógicas (`inline-size`, `margin-block`, `inset-inline-start`).
- Container queries para adaptar componentes; `@custom-media` solo en el layout de página.
- Sin `!important` fuera de la capa `motion`. Sin selectores por `id`. Sin `::ng-deep`.
- Sin `z-index` literales: tokens `layer.*`.
- Se animan solo `transform` y `opacity` (`02-frontend.md` §7.3).
- Orden de declaraciones: lo ordena Stylelint; no se discute a mano.

---

## 6. Java

- `record` para DTO, tipos de valor y comandos. Inmutabilidad por defecto; colecciones con
  `List.copyOf`.
- Sin Lombok. Sin herencia de implementación entre clases del dominio: composición.
- `Optional` solo como tipo de retorno; nunca en campos ni en parámetros.
- Sin `null` en la API pública de un módulo. `@NullMarked` (JSpecify) por paquete.
- El dominio no importa Spring, Jackson ni `jakarta.*`.
- Inyección por constructor, sin `@Autowired` en campos.
- Validación en el borde (Bean Validation en los `Request`) y en los constructores de los
  tipos de valor: un `LoginName` inválido no se puede construir.
- Excepciones de dominio no verificadas, una por caso de negocio; un solo
  `@RestControllerAdvice` las traduce a ProblemDetail.
- SQL en bloques de texto, siempre con parámetros con nombre.
- `java.time` con un `Clock` inyectado. Nunca `Instant.now()` sin reloj.
- Logs con SLF4J y parámetros (`{}`); nunca contraseñas, tokens ni emails.
- Formato con Spotless (google-java-format); Error Prone con los avisos como errores.

---

## 7. Commits y ramas

### 7.1 Commits convencionales

```text
<type>(<scope>): <summary in imperative, lower case, no period>

<body: why, not what — optional>
```

| Tipo | Uso |
| --- | --- |
| `feat` | Funcionalidad nueva |
| `fix` | Corrección |
| `refactor` | Cambio interno sin cambio de comportamiento |
| `test` | Solo pruebas |
| `docs` | Documentación |
| `style` | Formato, sin cambio de código |
| `perf` | Rendimiento |
| `build` | Dependencias, build |
| `ci` | Workflows |
| `chore` | Mantenimiento |

Ámbitos: la capa o el módulo. Front: `web-core`, `web-ui`, `web-motion`, `web-data`,
`web-widgets`, `web-layout`, `web-home`, `web-news`, `web-ranking`, `web-info`,
`web-downloads`, `web-register`, `web-wiki`, `web-search`, `web-mocks`. Otros: `web-api`
(contrato), `web-content`, `web-deploy`, `web-ci`, `web-docs`, `web-backend`.

```text
feat(web-ui): add countdown with rolling digits
fix(web-ranking): keep the page when the class filter changes
test(web-wiki): cover weapon rise with golden values
docs(web-docs): record the mock server decision in ADR 0011
```

Reglas:

- Un commit, un cambio lógico que compila y pasa las pruebas.
- Resumen de 72 caracteres como máximo.
- Un commit solo se hace cuando la tarea lo pide. Antes: `git status` y `git diff` completos
  para confirmar que entra solo lo de la unidad.
- Sin `--no-verify`. Si un hook falla, se arregla la causa.

### 7.2 Ramas e integración

```mermaid
gitGraph
  commit id: "dev"
  branch tema/web
  commit id: "base"
  branch tema/web-w1
  commit id: "W1"
  checkout tema/web
  merge tema/web-w1
  branch tema/web-w2a
  commit id: "W2a"
  checkout tema/web
  merge tema/web-w2a
```

- Rama de integración: `tema/web`, que sale de `dev`.
- Una rama por unidad: `tema/web-<unidad>` en minúsculas (`tema/web-w2a`, `tema/web-w4c`),
  creada desde la punta de `tema/web` cuando sus dependencias ya están integradas.
- Cada worker trabaja en su propio worktree. No toca archivos fuera de lo que su brief
  permite.
- El orquestador integra en `tema/web` con merge (sin *squash*, para conservar los commits
  convencionales) después de que el validador aprueba.
- Si `tema/web` avanzó, la rama de la unidad se actualiza con un merge de `tema/web` antes de
  validar. No se reescribe historia compartida.
- A `dev` se pasa **solo con pedido explícito del usuario**. Nunca se hace `push` sin pedido.

---

## 8. Finales de línea

Regla del proyecto: CRLF en lo propio, LF solo donde `.gitattributes` lo declara.

`web/.gitattributes`, listo para copiar:

```gitattributes
# Project-owned text: CRLF in the working tree.
*           text=auto eol=crlf

# Must be LF: executed inside Linux containers or by POSIX shells.
*.sh        text eol=lf
Dockerfile  text eol=lf
*.Dockerfile text eol=lf
gradlew     text eol=lf
.husky/*    text eol=lf
deploy/nginx/**  text eol=lf

# Binary: never normalised, never diffed as text.
*.png   binary
*.jpg   binary
*.jpeg  binary
*.webp  binary
*.avif  binary
*.ico   binary
*.woff2 binary
*.jar   binary
```

`.editorconfig` y Prettier (`"endOfLine": "crlf"`) usan el mismo criterio, para que el
formateador no pelee con Git.

Verificación, antes de cada commit y en la CI:

```text
git ls-files --eol -- web | findstr /C:"w/mixed"
```

No tiene que devolver nada. Un archivo `w/mixed` se normaliza antes de seguir; nunca se deja
para que lo encuentre el formateador o el build. Los archivos generados que no se versionan
no cuentan.

---

## 9. Documentación

| Documento | Dónde | Contenido |
| --- | --- | --- |
| README del proyecto | `web/README.md` | Qué es, una captura, cómo correrlo en tres comandos, arquitectura en una imagen, enlaces a `docs/` y la sección «Cómo está pensado» |
| README por carpeta de primer nivel | `web/api/`, `web/content/`, `web/frontend/`, `web/backend/`, `web/deploy/` | Qué hace, de qué depende, cómo se prueba |
| README por módulo del back | `backend/src/main/java/.../<módulo>/README.md` | Lo mismo, más sus puertos |
| Arquitectura | `web/docs/architecture/` | Estos documentos |
| ADR | `web/docs/adr/` | Una decisión por archivo, en MADR |
| Guía de operación | `web/docs/runbook.md` | Levantar, depurar, desplegar |

Un README tiene menos de una pantalla. Si necesita más, eso va a `docs/`.

**Cuándo hace falta un ADR:** cuando se elige entre opciones razonables y la elección cuesta
deshacerla: una dependencia de ejecución nueva, un cambio en los límites de las capas, un
cambio incompatible del contrato, una excepción a una regla de este documento o de
seguridad. Formato: «En dos frases», contexto, opciones, decisión, consecuencias y cómo se
verifica. Media página. Un ADR no se edita para cambiar la decisión: se escribe otro que lo
reemplaza y se marca el viejo como «Reemplazada por NNNN».

**Comentarios:**

- Explican el **porqué**, no el qué. Si hace falta explicar el qué, se renombra.
- TSDoc y Javadoc solo en la API pública de una capa o de un módulo (lo que exporta un
  `index.ts`, un puerto, un caso de uso). Una línea alcanza.
- Sin código comentado. Sin encabezados decorativos.
- `TODO` solo con la referencia a un issue: `// TODO(#123): …`. Uno sin issue no pasa la
  validación.

---

## 10. Olores que el validador rechaza

| Olor | Qué se hace en su lugar |
| --- | --- |
| Código duplicado (dos bloques iguales o casi) | Se extrae a `shared/util`, `shared/ui` o `widgets` |
| Un modelo escrito a mano para datos de la API | Se usa el tipo de `data-access/models`; si falta un campo, se cambia el contrato |
| Reglas de validación copiadas en el front | Salen del esquema Zod generado |
| `@if (x.isLoading())` suelto en una página | `toViewState` + `mu-async-view` |
| Colores, tamaños o duraciones literales | Tokens |
| Una feature que importa otra feature | `widgets/` o un token de `core` |
| `setInterval`, `setTimeout` o `requestAnimationFrame` fuera de `Clock` y `shared/motion` | `Clock` o el motor de movimiento |
| `innerHTML` | `mu-rich-text` |
| Comparar fechas para saber la fase del sitio | `LaunchStore.phase()` |
| `DatePipe` con formato a mano o unidades concatenadas | `shared/util/format` |
| Un botón o una tarjeta propios de una feature | El de `shared/ui`; si falta una variante, se agrega ahí |
| Animar `top`, `height`, `margin` | `transform` y `opacity` |
| Contenido oculto a la espera de una animación | `mu-reveal` dentro de `@supports` |
| Spinner solo | Skeleton con la forma real |
| `any`, `as`, `!`, `eslint-disable` sin motivo escrito | Tipos correctos |
| Clases «Utils» o «Helper» | Funciones puras por tema |
| Texto del sitio en inglés o sin `i18n` | Español con `i18n` |
| `skip`, `only` o esperas fijas en pruebas | Se arregla la prueba |
| Un criterio de aceptación sin prueba | Se escribe la prueba |
| Datos de ejemplo escritos en una plantilla (rates, fechas) | Vienen de la API o del mock |
| Archivos fuera de lo que el brief permite tocar | Se devuelve la unidad |
| Atribución a IA en un commit | Se rehace el commit |
