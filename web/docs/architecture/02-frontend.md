# 02 · Arquitectura del frontend

Angular 22, componentes standalone, sin zone.js, signals en todo. Este documento fija las
capas, el estado, el acceso a datos, el routing, los errores, el movimiento, la accesibilidad
y el idioma. Los briefs de la Etapa A lo citan por sección.

Versiones: W1 instala la última 22.x estable, la fija en `package.json` sin `^` y la anota en
el ADR 0012. Si al arrancar ya existe Angular 23, igual se usa la 22: una versión mayor recién
salida no es una base para una pieza de portfolio.

---

## 1. Capas y límites

### 1.1 Grafo de dependencias permitido

```mermaid
flowchart TD
  app[app raíz] --> layout
  app --> features
  app --> dev
  features --> widgets
  layout --> widgets
  features --> ui[shared/ui]
  layout --> ui
  widgets --> ui
  features --> da[data-access]
  layout --> da
  widgets -. solo tipos .-> da
  features --> core
  layout --> core
  widgets --> core
  da --> core
  ui --> motion[shared/motion]
  ui --> util[shared/util]
  motion --> util
  core --> util
  core --> motion
  da --> util
```

Reglas:

1. Una feature **nunca** importa otra feature. Lo que comparten dos features sube a
   `widgets/` (si tiene dominio) o a `shared/ui/` (si no lo tiene).
2. `shared/` no conoce el dominio: no importa `core`, `data-access`, `widgets`, `layout` ni
   `features`, y no usa `HttpClient`.
3. `widgets/` es presentación con dominio: recibe datos por `input()`. De `data-access` solo
   puede importar **tipos**, por `data-access/models`. No hace HTTP ni inyecta stores.
4. `core/` no importa nada de arriba: ni `data-access`, ni `widgets`, ni `layout`, ni
   `features`. De `shared/` usa `util` y, para observar media queries, `motion` (ADR 0031).
5. Cada carpeta de capa expone un `index.ts`. Desde afuera solo se importa ese `index.ts`;
   los imports profundos (`shared/ui/button/button`) están prohibidos fuera de su capa. La
   excepción: lo que llega al bundle inicial y las pantallas de entrada importan
   `@shared/ui/<componente>`, y `widgets` puede ofrecer un `initial.ts` (ADR 0032).
6. El código de `dev/` y de `features/kit/` no puede ser importado por nada que llegue a
   producción.
7. Lo que una feature necesita de otra en tiempo de ejecución (por ejemplo, el encabezado
   abre la paleta de búsqueda) se resuelve con un token de `core` cuya implementación provee
   la raíz `app.config.ts` con un `import()` dinámico. Ver §4.4.

### 1.2 Reglas de ESLint, listas para copiar

`eslint.config.js` (formato plano). W1 verifica la sintaxis contra la versión instalada de
`eslint-plugin-boundaries` y deja una prueba que demuestra que cada regla falla cuando debe
(ver §1.3).

```js
// @ts-check
import boundaries from 'eslint-plugin-boundaries';
import tseslint from 'typescript-eslint';
import angular from 'angular-eslint';

const LAYERS = [
  { type: 'app', pattern: 'src/app/*.ts', mode: 'file' },
  { type: 'core', pattern: 'src/app/core' },
  { type: 'shared-util', pattern: 'src/app/shared/util' },
  { type: 'shared-motion', pattern: 'src/app/shared/motion' },
  { type: 'shared-ui', pattern: 'src/app/shared/ui' },
  { type: 'data-access', pattern: 'src/app/data-access' },
  { type: 'widgets', pattern: 'src/app/widgets' },
  { type: 'layout', pattern: 'src/app/layout' },
  { type: 'feature', pattern: 'src/app/features/*', capture: ['feature'] },
  { type: 'dev', pattern: 'src/app/dev' },
];

const SHARED = ['shared-ui', 'shared-motion', 'shared-util'];

export default tseslint.config(
  {
    files: ['src/app/**/*.ts'],
    plugins: { boundaries },
    settings: {
      'boundaries/include': ['src/app/**/*'],
      'boundaries/elements': LAYERS,
      'import/resolver': { typescript: { alwaysTryTypes: true } },
    },
    rules: {
      'boundaries/no-unknown': 'error',
      'boundaries/no-unknown-files': 'error',
      'boundaries/element-types': [
        'error',
        {
          default: 'disallow',
          rules: [
            { from: 'shared-util', allow: [] },
            { from: 'shared-motion', allow: ['shared-util'] },
            { from: 'shared-ui', allow: ['shared-util', 'shared-motion'] },
            { from: 'core', allow: ['shared-util', 'shared-motion'] },
            { from: 'data-access', allow: ['core', 'shared-util'] },
            { from: 'widgets', allow: [...SHARED, 'core', 'data-access'] },
            { from: 'layout', allow: [...SHARED, 'core', 'data-access', 'widgets'] },
            {
              from: 'feature',
              allow: [
                ...SHARED,
                'core',
                'data-access',
                'widgets',
                ['feature', { feature: '${from.feature}' }],
              ],
            },
            { from: 'dev', allow: [...SHARED, 'core', 'data-access'] },
            { from: 'app', allow: [...SHARED, 'core', 'data-access', 'layout', 'feature', 'dev'] },
          ],
        },
      ],
      // Solo se entra a una capa por su index.ts
      'boundaries/entry-point': [
        'error',
        {
          default: 'disallow',
          rules: [
            { target: ['core', 'shared-util', 'shared-motion', 'shared-ui', 'layout'], allow: 'index.ts' },
            { target: ['data-access'], allow: ['models.ts', '*/index.ts'] },
            { target: ['widgets'], allow: '*/index.ts' },
            { target: ['feature'], allow: ['*.routes.ts', 'index.ts'] },
            { target: ['dev'], allow: 'index.ts' },
          ],
        },
      ],
    },
  },
  {
    // shared y widgets no hacen HTTP ni navegan por su cuenta
    files: ['src/app/shared/**/*.ts', 'src/app/widgets/**/*.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: [
            { name: '@angular/common/http', message: 'shared y widgets no hacen HTTP: reciben datos por input().' },
          ],
          patterns: [
            { group: ['**/data-access/*/**', '**/data-access/generated/**'], message: 'Desde widgets solo se importan tipos de data-access/models.' },
          ],
        },
      ],
    },
  },
  {
    // Nadie fuera de data-access toca el código generado
    files: ['src/app/**/*.ts'],
    ignores: ['src/app/data-access/**'],
    rules: {
      'no-restricted-imports': [
        'error',
        { patterns: [{ group: ['**/data-access/generated/**'], message: 'Importá desde data-access/<dominio> o data-access/models.' }] },
      ],
    },
  },
  {
    files: ['src/app/**/*.ts'],
    extends: [...tseslint.configs.strictTypeChecked, ...tseslint.configs.stylisticTypeChecked, ...angular.configs.tsRecommended],
    processor: angular.processInlineTemplates,
    rules: {
      '@typescript-eslint/no-explicit-any': 'error',
      '@typescript-eslint/explicit-member-accessibility': ['error', { accessibility: 'no-public' }],
      '@typescript-eslint/consistent-type-imports': 'error',
      '@typescript-eslint/switch-exhaustiveness-check': 'error',
      '@angular-eslint/prefer-on-push-component-change-detection': 'error',
      '@angular-eslint/prefer-signals': 'error',
      '@angular-eslint/prefer-inject': 'error',
      '@angular-eslint/no-empty-lifecycle-method': 'error',
      '@angular-eslint/component-selector': ['error', { type: 'element', prefix: 'mu', style: 'kebab-case' }],
      '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix: 'mu', style: 'camelCase' }],
      'no-restricted-globals': ['error', 'window', 'document', 'localStorage', 'sessionStorage', 'navigator'],
      'no-restricted-syntax': [
        'error',
        { selector: "CallExpression[callee.name='setInterval']", message: 'Usá el Clock de core/platform.' },
        { selector: "MemberExpression[property.name='innerHTML']", message: 'Usá mu-rich-text.' },
      ],
    },
  },
  {
    files: ['src/app/**/*.html'],
    extends: [...angular.configs.templateRecommended, ...angular.configs.templateAccessibility],
    rules: {
      '@angular-eslint/template/prefer-control-flow': 'error',
      '@angular-eslint/template/prefer-self-closing-tags': 'error',
      '@angular-eslint/template/no-inline-styles': 'error',
      // La CSP usa style-src-attr 'none': tampoco se enlazan estilos
      'no-restricted-syntax': [
        'error',
        { selector: 'BoundAttribute[name=/^(style|ngStyle)/]', message: 'Sin [style.x] ni [ngStyle]: usá clases, data-* o CSS.' },
      ],
      '@angular-eslint/template/i18n': ['error', { checkId: false, checkText: true, checkAttributes: true, ignoreAttributes: ['class', 'routerLink', 'href', 'src'] }],
    },
  },
);
```

`no-restricted-globals` existe por el SSR: `window`, `document` y el almacenamiento solo se
tocan desde los servicios de `core/platform/`, que saben si corren en el servidor. La única
excepción con `eslint-disable` justificado es `shared/motion`, que usa `inject(DOCUMENT)`.

### 1.3 Prueba de las reglas

`frontend/tools/boundaries.spec.ts` corre ESLint por API sobre seis archivos de ejemplo
(`tools/boundaries-fixtures/`) que violan una regla cada uno: feature que importa otra
feature, `shared/ui` que importa `data-access`, `widgets` que importa `HttpClient`, import
profundo, `core` que importa `features` e import directo de `generated/`. La prueba exige que
cada archivo dé exactamente el error esperado. Así una actualización del plugin no deja las
reglas mudas sin que nadie lo note.

---

## 2. Estado

### 2.1 Tres clases de estado, un lugar para cada una

| Clase | Ejemplos | Dónde vive | Con qué |
| --- | --- | --- | --- |
| Estado de servidor que usa una sola pantalla | Listado de noticias, una nota, descargas | La página lo pide | `httpResource` generado por Orval (§3) |
| Estado de servidor compartido por varias partes a la vez | Apertura, ajustes del sitio, estado del servidor | `data-access/<dominio>/`, `providedIn: 'root'` | `signalStore` con un `httpResource` adentro |
| Estado de interfaz que se puede compartir por enlace | Pestaña y filtros del ranking, categoría de noticias, filtros del catálogo | La URL (query params) | `queryParam()` de `core/routing` (§2.4) |
| Estado de interfaz complejo que no va en la URL | Simulador de item, comparador de sets, paleta de búsqueda | `features/<feature>/<nombre>.store.ts`, provisto en la ruta | `signalStore` |
| Preferencias del usuario | Aviso cerrado, «reducir animaciones» | `core/preferences/` | `signalStore` + `StorageService` |

Regla de decisión: **primero `httpResource`, después la URL, y un store solo si hay tres o
más datos relacionados o estado derivado que usan varios componentes.** Un `signal()` suelto
en el componente alcanza para lo demás (un desplegable abierto, un campo de búsqueda).

No hay otros mecanismos: nada de `BehaviorSubject` como estado, nada de servicios con campos
mutables. RxJS se usa solo donde hay flujos de eventos de verdad (debounce de la búsqueda).

### 2.2 Forma de un store

```ts
// features/wiki/item/item-simulator.store.ts
import { computed } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';

interface ItemSimulatorState {
  readonly level: number;
  readonly excellent: boolean;
  readonly ancient: boolean;
  readonly option: number;
}

const INITIAL: ItemSimulatorState = { level: 0, excellent: false, ancient: false, option: 0 };

export const ItemSimulatorStore = signalStore(
  withState(INITIAL),
  withComputed((store) => ({
    config: computed(() => ({
      level: store.level(),
      excellent: store.excellent(),
      ancient: store.ancient(),
      option: store.option(),
    })),
  })),
  withMethods((store) => ({
    setLevel(level: number): void {
      patchState(store, { level: clampLevel(level) });
    },
    toggleAncient(): void {
      // Regla del dominio: ancient implica excellent (wiki/domain/item-options.ts)
      patchState(store, (s) => applyAncientToggle(s));
    },
  })),
);
```

- El estado es inmutable y `readonly`.
- Las reglas del dominio no se escriben en el store: se llaman desde funciones puras
  (`features/wiki/domain`, `shared/util`), que tienen sus propias pruebas.
- Los stores de feature **no** llevan `providedIn: 'root'`: se proveen en `providers` de la
  ruta, así su vida es la de la pantalla.

### 2.3 Los tres stores de raíz

| Store | Archivo | Estado | Expone |
| --- | --- | --- | --- |
| `LaunchStore` | `data-access/launch/launch.store.ts` | Respuesta de `GET /launch` y desfase con el reloj del servidor | `phase()` (`'pre-launch' \| 'live'`), `opensAt()`, `confirmed()`, `timeZone()`, `remaining()` (`{days, hours, minutes, seconds}`), `now()` (hora del servidor, tic de 1 s), `viewState()` |
| `SiteStore` | `data-access/site/site.store.ts` | Respuesta de `GET /site` | `tagline()`, `community()`, `announcement()`, `features()`, `turnstileSiteKey()`, `viewState()` |
| `ServerStatusStore` | `data-access/server/server-status.store.ts` | Respuesta de `GET /server/status`, refrescada cada 30 s mientras la pestaña está visible | `status()`, `isOnline()`, `playersOnline()` |

`LaunchStore` es la única fuente de la fase del sitio. La portada, la barra de aviso, el
estado vacío del ranking y el título del formulario de registro leen `phase()`; ninguno
compara fechas por su cuenta.

Reloj: `now()` sale de `Clock` (`core/platform/clock.ts`), el único lugar con un temporizador
de un segundo. `Clock` se detiene cuando la pestaña no está visible y no corre en el
servidor (ahí devuelve la hora del render). El desfase se calcula una vez por respuesta:
`offset = Date.parse(serverTime) - clientNowAlRecibir`.

### 2.4 Estado en la URL

`core/routing/query-param.ts` expone una sola función:

```ts
export interface QueryParamCodec<T> {
  parse(raw: string | null): T;
  serialize(value: T): string | null; // null quita el parámetro
}

/** Signal de lectura y escritura respaldado por un query param de la ruta actual. */
export function queryParam<T>(name: string, codec: QueryParamCodec<T>): WritableSignal<T>;
```

Escribir navega con `queryParamsHandling: 'merge'` y `replaceUrl: true`. Los códecs comunes
(`stringCodec`, `intCodec(min, max, fallback)`, `enumCodec(values, fallback)`,
`booleanCodec`) están en el mismo archivo. Ranking, noticias y el catálogo de la wiki usan
esta función; ninguno lee `ActivatedRoute` a mano.

---

## 3. Acceso a datos

### 3.1 Generación con Orval

`orval.config.ts` genera tres salidas desde `../api/openapi.yaml`:

| Salida | Destino | Contenido |
| --- | --- | --- |
| `api` | `src/app/data-access/generated/` | Modelos y cliente de Angular: funciones `httpResource` para los `GET` y servicios con `HttpClient` para las mutaciones (`override.angular.retrievalClient`) |
| `schemas` | `src/app/data-access/generated/schemas/` | Esquemas de Zod (`client: 'zod'`) con las restricciones del contrato |
| `mocks` | `mocks/generated/` | Handlers de MSW con `useExamples: true` y fakers |

Opciones fijas: `mode: 'tags-split'`, `namingConvention: 'kebab-case'`, `baseUrl` vacío (la
base la pone el interceptor) y `prettier: true`. W1 confirma los nombres exactos de las
opciones en la documentación de la versión instalada de Orval 8 y los deja en el ADR 0010.
Si la salida `httpResource` no estuviera disponible, se generan los servicios con
`HttpClient` y cada dominio envuelve sus lecturas con `rxResource` en su `index.ts`: las
pantallas no cambian, porque solo conocen ese `index.ts`.

Scripts de `package.json`:

```json
{
  "api:lint": "spectral lint ../api/openapi.yaml --ruleset ../api/.spectral.yaml",
  "api:generate": "orval --config orval.config.ts",
  "tokens:build": "style-dictionary build --config style-dictionary.config.mjs",
  "wiki:sync": "tsx scripts/sync-wiki-data.ts",
  "generate": "npm run api:generate && npm run tokens:build && npm run wiki:sync",
  "prestart": "npm run generate",
  "prebuild": "npm run generate",
  "pretest": "npm run generate"
}
```

### 3.2 Puerta de cada dominio

Cada carpeta `data-access/<dominio>/` tiene un `index.ts` que reexporta lo que las pantallas
pueden usar: las funciones de recurso generadas, el store de raíz si lo hay y nada más.

```ts
// data-access/news/index.ts
export { listNewsResource, getNewsArticleResource } from '../generated/news/news';
export type { NewsListParams } from '../generated/models';
```

Los tipos se importan siempre de `data-access/models`. Si un tipo generado necesita un nombre
mejor para el dominio, se le pone un alias ahí y en ningún otro lado.

**No se escriben modelos a mano** para datos de la API. Si a una pantalla le falta un campo,
se cambia `openapi.yaml`.

### 3.3 Configuración de HTTP

```ts
// app.config.ts (extracto)
provideHttpClient(
  withFetch(),
  withInterceptors([apiBaseUrlInterceptor, retryInterceptor, problemInterceptor]),
),
provideClientHydration(
  withIncrementalHydration(),
  withEventReplay(),
  withHttpTransferCacheOptions({ filter: isTransferable }),
),
```

| Interceptor | Archivo | Qué hace |
| --- | --- | --- |
| `apiBaseUrlInterceptor` | `core/http/api-base-url.interceptor.ts` | Antepone `API_BASE_URL` a las URL que empiezan con `/api`. En el navegador es `''` (mismo origen); en el SSR es la URL interna del back o del mock (`MU_API_ORIGIN`) |
| `retryInterceptor` | `core/http/retry.interceptor.ts` | Reintenta solo `GET`, dos veces (300 ms y 900 ms), ante error de red, 502, 503 o 504. Nunca reintenta mutaciones |
| `problemInterceptor` | `core/http/problem.interceptor.ts` | Convierte todo `HttpErrorResponse` en un `ApiError` con un `Problem` adentro (§5.1) |

`isTransferable` deja afuera de la caché de transferencia a `/api/launch` y a
`/api/server/status`: el navegador los vuelve a pedir al hidratar, porque llevan la hora y el
estado en vivo.

En la Etapa A se agrega, solo en modo mock, `mockScenarioInterceptor` (`dev/`): en el SSR
copia la cookie `mu_scenario` del pedido entrante al pedido hacia el servidor de mocks.

### 3.4 El servidor de mocks (Etapa A)

El mock **no** es un service worker en el navegador. Es un proceso Node (`mocks/server.ts`)
que monta los handlers de MSW como middleware de Express en el puerto 4010 (ADR 0011). Dos
motivos:

1. Con SSR, el servidor de Angular también pide datos, y un service worker no existe ahí.
2. Los service workers exigen HTTPS o `localhost`. El usuario va a revisar el sitio desde su
   celular por la red local, donde un service worker no se registra.

```mermaid
flowchart LR
  B[Navegador] -- /api --> P[ng serve: proxy] --> M[Servidor de mocks :4010]
  S[SSR de Angular] -- MU_API_ORIGIN --> M
  V[Vitest] -- msw/node, mismos handlers --> H[(handlers)]
  M --> H
```

- **Handlers:** primero los del escenario activo, después los escritos a mano de
  `mocks/handlers/` (paginación, filtros y registro con estado en memoria) y al final los
  generados por Orval. MSW usa el primero que coincide.
- **Escenario:** se elige por pedido con la cookie `mu_scenario`. Sin cookie, vale
  `pre-launch`. Como va por pedido, Playwright corre escenarios distintos en paralelo.
- **Latencia:** todos los handlers pasan por `withLatency()`, que agrega 120 ms; el escenario
  `slow` lo sube a 2500 ms.
- **Contenido:** `mocks/content.ts` lee `web/content/` y convierte el Markdown a HTML con
  `marked` y una lista de etiquetas permitidas. Es el mismo contenido que va a leer el back.
- **Fidelidad:** `mocks/contract.spec.ts` llama a cada operación del contrato en cada
  escenario y valida la respuesta contra los esquemas de Zod generados. Un mock que se
  aparta del contrato rompe la CI.

Escenarios (`mocks/scenarios/`):

| Nombre | Qué simula |
| --- | --- |
| `pre-launch` | Antes de la apertura, fecha a confirmar. Ranking vacío. **Por defecto** |
| `pre-launch-confirmed` | Antes de la apertura, fecha confirmada, faltan 3 días |
| `launch-imminent` | Faltan 20 segundos: sirve para ver el cambio de modo |
| `live` | Servidor en línea, 184 jugadores, ranking con 240 personajes |
| `live-offline` | Después de la apertura, servidor caído |
| `maintenance` | Estado `maintenance` y aviso de mantenimiento |
| `empty` | Sin noticias, sin eventos, ranking vacío, sin parche |
| `errors` | Todas las lecturas responden 500 con ProblemDetail |
| `network-down` | El servidor de mocks corta la conexión |
| `slow` | 2500 ms de latencia |
| `registration-closed` | `features.registration = false` |
| `launcher` | `features.launcher = true`, con manifiesto y tarjeta del launcher |
| `xss` | Textos de la API con HTML y scripts hostiles, para probar el escapado y la CSP (lo agrega W1c) |
| `turnstile-fails` | La verificación de Turnstile falla siempre (lo agrega W4f) |

El panel de desarrollo (`dev/scenario-panel`) lista los escenarios, escribe la cookie y
recarga. Solo existe si `isDevMode()` o si el build es de configuración `mock`.

---

## 4. Routing y render

### 4.1 Rutas

```ts
// app.routes.ts
export const APP_ROUTES: Routes = [
  {
    path: '',
    component: Shell,
    children: [
      { path: '', pathMatch: 'full', loadChildren: () => import('./features/home/home.routes') },
      { path: 'informacion', loadChildren: () => import('./features/information/information.routes') },
      { path: 'noticias', loadChildren: () => import('./features/news/news.routes') },
      { path: 'ranking', loadChildren: () => import('./features/ranking/ranking.routes') },
      { path: 'descargas', loadChildren: () => import('./features/downloads/downloads.routes') },
      { path: 'registro', loadChildren: () => import('./features/register/register.routes') },
      { path: 'acceder', loadChildren: () => import('./features/sign-in/sign-in.routes') },
      { path: 'legal', loadChildren: () => import('./features/legal/legal.routes') },
      { path: 'wiki', loadChildren: () => import('./features/wiki/wiki.routes') },
      ...DEV_ROUTES, // '_kit'; arreglo vacío en producción
      { path: '**', loadChildren: () => import('./features/not-found/not-found.routes') },
    ],
  },
];
```

Cada `*.routes.ts` hace `export default` de su arreglo `Routes`. Cada ruta declara `title`
(texto sin la marca; `MuTitleStrategy` le agrega « · MU Dynasty») y `data.description` para
la meta descripción.

Proveedores del router:

```ts
provideRouter(
  APP_ROUTES,
  withComponentInputBinding(),
  withViewTransitions({ skipInitialTransition: true }),
  withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }),
  withPreloading(HoverPreloadStrategy),
),
{ provide: TitleStrategy, useClass: MuTitleStrategy },
```

`HoverPreloadStrategy` (`core/routing/`) precarga el trozo de una ruta cuando el puntero pasa
por un enlace que apunta a ella, o cuando el enlace entra en pantalla en táctil. La directiva
`muPreload` de `shared/ui/link` le avisa. Los enlaces de la cáscara y los botones del hero que
llevan a `/registro` precargan solo al pasar, enfocar o tocar (ADR 0033).

| Ruta | Feature | Título |
| --- | --- | --- |
| `/` | `home` | «MU Dynasty · Reforge» (sin sufijo) |
| `/informacion` | `information` | Información del servidor |
| `/noticias`, `/noticias/:slug` | `news` | Noticias / título de la nota |
| `/ranking` | `ranking` | Ranking |
| `/descargas` | `downloads` | Descargas |
| `/registro` | `register` | Crear cuenta |
| `/acceder` | `sign-in` | Acceder |
| `/legal/terminos`, `/legal/privacidad`, `/legal/reglas` | `legal` | Términos / Privacidad / Reglas |
| `/wiki`, `/wiki/items/:slug`, `/wiki/sets`, `/wiki/sets/:slug`, `/wiki/ancient`, `/wiki/refinamiento` | `wiki` | Wiki / nombre del item |
| `/_kit` | `kit` | Solo desarrollo |
| `**` | `not-found` | Página no encontrada |

### 4.2 Modo de render por ruta

```ts
// app.routes.server.ts
export const SERVER_ROUTES: ServerRoute[] = [
  { path: 'wiki', renderMode: RenderMode.Prerender },
  { path: 'wiki/items/:slug', renderMode: RenderMode.Prerender, getPrerenderParams: wikiItemParams },
  { path: 'wiki/sets', renderMode: RenderMode.Prerender },
  { path: 'wiki/sets/:slug', renderMode: RenderMode.Prerender, getPrerenderParams: wikiSetParams },
  { path: 'wiki/ancient', renderMode: RenderMode.Prerender },
  { path: 'wiki/refinamiento', renderMode: RenderMode.Prerender },
  { path: '_kit', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Server },
];
```

Regla (ADR 0015): **se prerenderiza solo lo que depende de datos versionados en el repo**
(la wiki). Todo lo demás se renderiza en el servidor por pedido, porque sale de la API y
tiene que poder cambiar sin desplegar. Si esas páginas se prerenderizaran, la caché de
transferencia dejaría datos del día del build en la pantalla.

Las páginas que no existen responden 404 de verdad: la ruta `**` y las páginas que reciben
un 404 de la API (`/noticias/:slug`, `/wiki/items/:slug`) llaman a `setNotFound()` de
`core/seo`, que pone el estado 404 en `RESPONSE_INIT` cuando corre en el servidor.

`/registro` necesita su propio documento: al llegar navegando desde otra página, su guarda lo
vuelve a pedir al servidor para que valga la CSP que admite Turnstile (ADR 0035).

### 4.3 Hidratación y `@defer`

- Hidratación incremental con repetición de eventos. Lo que está debajo del primer
  pantallazo va en `@defer (hydrate on viewport)`.
- `@defer (on viewport)` con `@placeholder` de tamaño fijo para lo que además conviene no
  descargar hasta que se vea (gráficos de la wiki, tabla larga del ranking).
- Todo `@placeholder` y todo skeleton reservan el alto final. El CLS máximo es 0,05.
- Regla para el hero: el contenido de texto del hero no va en `@defer`. Sí van diferidas las
  capas decorativas (fuego, brasas, rayos): `@defer (hydrate never)` porque no tienen
  interacción, y su CSS arranca solo.

Bloques de la portada y cómo se cargan:

| Bloque | Carga |
| --- | --- |
| Barra de aviso, encabezado, texto y botones del hero, franja de datos | Normal (primer pantallazo) |
| Capas decorativas del hero | `hydrate never` |
| Qué tiene de especial | `hydrate on viewport` |
| Noticias, ranking corto, próximo evento, FAQ, comunidad | `@defer (on viewport; hydrate on viewport)` |

### 4.4 Tokens de enlace entre capas

Cuando el layout necesita disparar algo que vive en una feature, usa un token de `core`:

```ts
// core/routing/search-launcher.ts
export interface SearchLauncher {
  open(initialQuery?: string): void;
}
export const SEARCH_LAUNCHER = new InjectionToken<SearchLauncher>('SEARCH_LAUNCHER', {
  factory: () => ({ open: () => undefined }), // sin búsqueda instalada, no hace nada
});
```

`app.config.ts` provee la implementación real con `import('./features/search')`. El
encabezado solo conoce el token.

---

## 5. Errores y los cuatro estados de una vista

### 5.1 Un solo tipo de error

```ts
// shared/util/problem.ts
export interface Problem {
  readonly kind: 'network' | 'not-found' | 'validation' | 'conflict' | 'rate-limited' | 'unavailable' | 'unexpected';
  readonly status: number;      // 0 si no hubo respuesta
  readonly code: string;        // código estable del contrato, por ejemplo 'login-name-taken'
  readonly title: string;
  readonly detail: string | null;
  readonly traceId: string | null;
  readonly fieldErrors: readonly FieldProblem[];
  readonly retryAfterSeconds: number | null;
  readonly extensions: Readonly<Record<string, unknown>>;
}
```

`problemInterceptor` arma el `Problem` a partir de `application/problem+json`. Si la
respuesta no es un ProblemDetail (un 502 de nginx, por ejemplo), arma uno genérico con
`kind: 'unavailable'` o `'unexpected'`. Las pantallas nunca ven un `HttpErrorResponse`.

Los textos de error que ve el usuario salen de `core/errors/problem-messages.ts`, un mapa de
`code` a mensaje en español con la acción a tomar. El `detail` del servidor no se muestra
tal cual, salvo en validación de campos.

### 5.2 Los cuatro estados, escritos una vez

```ts
// shared/util/view-state.ts
export type ViewState<T> =
  | { readonly status: 'loading' }
  | { readonly status: 'empty' }
  | { readonly status: 'error'; readonly problem: Problem }
  | { readonly status: 'offline' }
  | { readonly status: 'ready'; readonly value: T; readonly refreshing: boolean };
```

```ts
// core/http/to-view-state.ts
export function toViewState<T>(
  resource: HttpResourceRef<T | undefined>,
  options?: { isEmpty?: (value: T) => boolean },
): Signal<ViewState<T>>;
```

Reglas de `toViewState`:

- Sin valor y cargando → `loading`.
- Con error y sin conexión (`ConnectivityService.online() === false`, o `kind: 'network'`)
  → `offline`.
- Con error → `error`.
- Con valor y `isEmpty(value)` → `empty`.
- Con valor → `ready`, y `refreshing: true` si se está volviendo a pedir. **Una recarga no
  vuelve a mostrar el skeleton:** el contenido anterior queda en pantalla.

El componente `mu-async-view` de `shared/ui` recibe ese estado y elige qué plantilla mostrar:

```html
<mu-async-view [state]="news()" (retry)="newsResource.reload()">
  <ng-template muReady let-page>…</ng-template>
  <ng-template muLoading><mu-news-card-skeleton [count]="3" /></ng-template>
  <ng-template muEmpty>
    <mu-empty-state i18n-title title="Todavía no hay noticias" icon="scroll">
      <a mu-button variant="outline" [href]="discordUrl()" i18n>Seguinos en Discord</a>
    </mu-empty-state>
  </ng-template>
</mu-async-view>
```

`muError` y `muOffline` tienen plantilla por defecto (mensaje según el `Problem`, botón
«Reintentar», y en `offline` un aviso de que se reintenta solo al volver la conexión), así
que una página solo las declara si necesita algo distinto. `muLoading` y `muEmpty` son
obligatorias: no hay skeleton ni vacío genéricos.

Ninguna página escribe `@if (resource.isLoading())` a mano. El validador lo busca.

### 5.3 Errores de mutaciones

El registro es la única mutación del sitio. Sus errores se muestran dentro del formulario:
los de campo, al lado del campo; los generales, en un `mu-alert` arriba del botón, con foco
movido al aviso. `mu-toast` queda para confirmaciones cortas («Enlace copiado»).

### 5.4 Errores no previstos

`GlobalErrorHandler` (`core/errors/`) registra el error con `LoggerService` y muestra un
toast genérico una sola vez por minuto. En el SSR, un error al renderizar una ruta devuelve
la página de error con estado 500 y sin detalle interno.

---

## 6. Formularios

Signal Forms (`@angular/forms/signals`), que es estable desde Angular 22 (ADR 0012). Las
reglas de validación **no se escriben en el front**: salen de los esquemas de Zod que Orval
genera desde el contrato.

```ts
// features/register/register.form.ts
const model = signal<RegisterFormModel>(EMPTY_REGISTER_FORM);
export const registerForm = form(model, (path) => {
  validateStandardSchema(path, createAccountBody); // esquema generado
  validate(path.passwordRepeat, ({ value, valueOf }) =>
    value() === valueOf(path.password) ? undefined : customError({ kind: 'password-mismatch' }),
  );
});
```

Lo único que el front agrega es lo que no existe en el contrato: «repetir contraseña» y el
medidor de fuerza. W4f verifica el nombre exacto de `validateStandardSchema` en la versión
instalada; si no existiera, escribe un único adaptador `zodValidator(schema)` en
`core/forms/` y lo usa igual.

Reglas de experiencia (plan §5.0b): se valida al salir del campo y al enviar, nunca mientras
se escribe por primera vez; los mensajes salen de `core/forms/validation-messages.ts`; un
error del servidor nunca borra lo escrito; cada campo lleva su `autocomplete`.

---

## 7. Sistema de movimiento

Un solo motor, hecho de CSS. JavaScript interviene en tres lugares y en ninguno anima
cuadro por cuadro una propiedad de layout (ADR 0016).

**Cambio respecto del plan (§4.6):** se elimina el `<canvas>` en un Web Worker con
OffscreenCanvas. El diseño aprobado (`Apertura.dc.html`) no tiene ningún canvas: las alas,
el fuego, las brasas, los rayos y la niebla son SVG y CSS. Un segundo motor sería código
que el diseño no pide, y el worker no existe en el SSR.

### 7.1 Piezas del motor (`shared/motion/`)

| Pieza | Tipo | Qué hace |
| --- | --- | --- |
| Tokens de movimiento | CSS (Style Dictionary) | Duraciones, curvas y distancias. Ningún componente escribe un valor suelto |
| `styles/motion.css` | CSS global, capa `motion` | Los keyframes compartidos, las clases de entrada y salida, el revelado con scroll y el interruptor de movimiento reducido |
| `MotionService` | Servicio de raíz | Resuelve la preferencia efectiva (`reduced()`), escribe `data-motion` en `<html>` y expone `prefersFinePointer()` |
| `muParallaxScene` | Directiva | Escribe `--px` y `--py` (de −1 a 1) en el host según el puntero |
| `muAmbient` | Directiva | Pausa las animaciones de ambiente del host cuando no se ve |
| `withViewTransitions` | Router | Transición entre páginas |

### 7.2 Tokens

| Token | Valor | Uso |
| --- | --- | --- |
| `--mu-duration-instant` | `150ms` | Hover, foco, presionado |
| `--mu-duration-quick` | `240ms` | Entrada y salida de elementos chicos |
| `--mu-duration-base` | `400ms` | Paneles, cajón, cambio de pestaña |
| `--mu-duration-slow` | `700ms` | Revelado de secciones |
| `--mu-duration-entrance` | `1000ms` | Entrada del hero |
| `--mu-ease-out-soft` | `cubic-bezier(.2, .7, .3, 1)` | Entradas (la curva del diseño aprobado) |
| `--mu-ease-in-out` | `cubic-bezier(.45, 0, .55, 1)` | Bucles de ambiente |
| `--mu-ease-emphasis` | `cubic-bezier(.2, 0, 0, 1)` | Cambio de página, cajón |
| `--mu-distance-rise` | `24px` | Desplazamiento de las entradas |
| `--mu-parallax-max` | `12px` | Recorrido máximo del parallax |

Los bucles de ambiente del hero tienen sus duraciones en `features/home/…/hero-scene.css`
como propiedades propias (`--hero-aura: 5s`, `--hero-flap: 6s`, `--hero-flash: 11s`,
`--hero-drift: 20s`): son parte del arte del hero, no del sistema.

### 7.3 Reglas

1. Solo se animan `transform`, `opacity` y, en trazos SVG, `stroke-dashoffset`. Nunca
   `top`, `left`, `width`, `height`, `margin` ni `box-shadow`.
2. Entrada y salida de elementos con `animate.enter` y `animate.leave` y las clases de
   `motion.css` (`mu-enter-rise`, `mu-enter-fade`, `mu-leave-fade`). No se usa
   `@angular/animations`.
3. Revelado con scroll: clase `mu-reveal` (atributo `data-reveal="rise | fade"`), definida
   dentro de `@supports (animation-timeline: view())`. Sin soporte, el contenido se ve
   quieto. **Nunca** se oculta contenido esperando una animación.
4. `will-change` solo en las capas del hero con parallax, y se quita cuando `muAmbient`
   pausa la escena.
5. Ningún efecto de gran área destella más de tres veces por segundo (WCAG 2.3.1). El único
   destello de gran área es el del cielo: dos picos cada 11 s.
6. Nada de `setInterval` ni `requestAnimationFrame` fuera de `shared/motion` y de `Clock`.

### 7.4 Movimiento reducido

`MotionService.reduced()` es verdadero si el sistema pide menos movimiento o si el usuario
activó «Reducir animaciones» (preferencia guardada por `core/preferences`, que se la pasa al
servicio al arrancar). El servicio escribe `data-motion="reduced"` o `"full"` en `<html>`.

`motion.css` apaga todo en un solo lugar:

```css
@layer motion {
  @media (prefers-reduced-motion: reduce) {
    :root:not([data-motion='full']) :is(*, *::before, *::after):not([data-motion='state']) {
      animation: none !important;
    }
    :root:not([data-motion='full']) :is(*, *::before, *::after) {
      transition-duration: 0.01ms !important;
      scroll-behavior: auto !important;
    }
    :root:not([data-motion='full']) .mu-motion-only { display: none !important; }
  }
  :root[data-motion='reduced'] :is(*, *::before, *::after):not([data-motion='state']) {
    animation: none !important;
  }
  :root[data-motion='reduced'] :is(*, *::before, *::after) {
    transition-duration: 0.01ms !important;
    scroll-behavior: auto !important;
  }
  :root[data-motion='reduced'] .mu-motion-only { display: none !important; }
}
```

- La primera regla funciona antes de que cargue JavaScript, con la preferencia del sistema.
- **Animaciones de estado.** `data-motion="state"` en un elemento exime **su** animación del
  apagado: sirve para las que no mueven nada y solo expresan estado, como la que muestra u
  oculta «Volver arriba» (`mu-back-to-top`) según el scroll. Apagarla dejaba el botón siempre
  visible. Una animación eximida solo puede cambiar `visibility` y `opacity`, y en un solo
  paso: nunca `transform`, `translate` ni nada que desplace. Las transiciones y el scroll
  suave se apagan igual. Lo vigila `e2e/pages/kit-motion.spec.ts`.
- `:is()` no admite pseudo-elementos: `motion.css` repite las reglas para `::before`,
  `::after` y `::view-transition-*`, que no tienen exención.
- `.mu-motion-only` marca lo que **solo existe animado** (brasas, lenguas de fuego, rayos,
  destello): con movimiento reducido se oculta, no queda congelado a medio dibujar.
- Las transiciones entre páginas se apagan con `::view-transition-group(*) { animation: none }`
  bajo la misma condición.
- El interruptor está en el pie. Con movimiento reducido, la cuenta regresiva cambia los
  números sin deslizarlos.

### 7.5 El hero en capas

Referencia: `Apertura.dc.html`. Vive en `features/home/components/hero-scene/`.

**Sistema de coordenadas.** El arte del fondo mide 2000 × 1125 px y la capa de alas está
dibujada sobre un recorte exacto de esa imagen (x 780 a 1450, y 0 a 660). Por eso todas las
capas de arte van dentro de un contenedor «escena» con la proporción de la imagen, y se
ubican en porcentajes de la escena. Si la escena cambia de tamaño, las alas siguen calzando
sin una sola cuenta en JavaScript.

```css
.hero { position: relative; block-size: var(--hero-block-size); overflow: clip; isolation: isolate; container-type: size; }
.hero__scene {
  position: absolute;
  aspect-ratio: 2000 / 1125;
  /* equivale a object-fit: cover con object-position: 62% 30% */
  inline-size: max(100cqi, 100cqb * 2000 / 1125);
  inset-inline-start: calc((100cqi - max(100cqi, 100cqb * 2000 / 1125)) * 0.62);
  inset-block-start: calc((100cqb - max(100cqi, 100cqb * 2000 / 1125) * 1125 / 2000) * 0.30);
}
.hero__wings { position: absolute; left: 39%; top: 0; width: 33.5%; height: 58.667%; }
```

En el escritorio de referencia (hero de 1440 × 800) eso da una escena de 1440 × 810 con
desplazamiento vertical de −3 px, y las alas quedan en `left: 562px; top: -3px;
width: 482px; height: 475px`, que son los valores del diseño.

**Capas, de atrás hacia adelante:**

| # | Capa | Contenedor | Implementación | Movimiento |
| --- | --- | --- | --- | --- |
| 1 | Paisaje | Escena | `<img>` AVIF/WebP con `srcset`, `fetchpriority="high"`, `alt=""` | Parallax, profundidad 0,25 |
| 2 | Tinte violeta | Hero | `div` con `background: #6b4fa0; mix-blend-mode: color; opacity: .55` | Ninguno |
| 3 | Velo oscuro | Hero | Dos gradientes (de izquierda a derecha y hacia abajo) | Ninguno |
| 4 | Textura de alas | Escena | `<img>` de `alas-textura.webp`, `opacity: .75; filter: saturate(.85)`, máscara lineal | Parallax 0,6 |
| 5 | Aura de las alas | Escena | Un SVG estático (`viewBox 0 0 670 660`) con los contornos de `alas-contornos.json` en tres pasadas de desenfoque, `mix-blend-mode: screen`, `opacity: .55` | Parallax 0,6 |
| 6 | Fuego y brasas | Escena | 14 lenguas y 28 brasas, `.mu-motion-only` | `alaTongue` y `alaEmber` |
| 7 | Destello del cielo | Hero | Gradiente radial, `mix-blend-mode: screen`, `.mu-motion-only` | `flash`, 11 s |
| 8 | Niebla baja | Hero | Dos gradientes radiales | `drift`, 20 s, ida y vuelta |
| 9 | Rayos e impactos | Escena | SVG con `viewBox="0 -3 1440 810"`: se reutilizan los trazos del diseño sin recalcular | `strike`, `impact`, `glint` |
| 10 | Contenido | Hero | Logo, fecha, cuenta regresiva, botones | Entrada `rise`, 1 s, una vez |

El contenido (capa 10) no está en la escena: es HTML normal en el flujo, y es lo que define
el alto mínimo del hero.

En celular y tablet la escena tiene un tamaño fijo, según los tableros de esos anchos, y la
entrada no incluye el paisaje.

**Implementación del fuego.** Las lenguas y las brasas son elementos HTML (`<i>`) generados
con `@for` a partir de una constante tipada (`hero-fire.data.ts`: posición en porcentaje de
la capa de alas, duración, retardo y deriva). No van como hijos de un SVG con filtro: un
hijo animado dentro de un grupo con `feGaussianBlur` obliga a recalcular el filtro en cada
cuadro, en el hilo principal. Como `<i>` con `background: radial-gradient(...)` y animación
de `transform` y `opacity`, las compone la GPU. Los valores de posición, duración y retardo
son los del diseño aprobado, convertidos una vez a porcentaje. Como la CSP no permite
atributos `style` (`06-seguridad.md` §4.3), esos valores no se enlazan en la plantilla: un
script genera una regla CSS por partícula (`:nth-child`) a partir de la constante.

**Rayos.** Sí quedan en SVG, porque dibujarse con `stroke-dashoffset` es lo que les da el
efecto. Para acotar el costo: el SVG de rayos ocupa solo la franja derecha de la escena
donde caen, y el desenfoque del halo se aplica a un trazo aparte, no al grupo entero.

**Parallax.** `muParallaxScene` en `.hero` escucha `pointermove` solo si
`(hover: hover) and (pointer: fine)` y el movimiento no está reducido. Guarda la posición y
la aplica en un único `requestAnimationFrame` con interpolación (factor 0,08 por cuadro),
escribiendo `--px` y `--py`. Cada capa se mueve con CSS:

```css
.hero__layer { translate: calc(var(--px, 0) * var(--depth) * var(--mu-parallax-max)) calc(var(--py, 0) * var(--depth) * var(--mu-parallax-max)); }
```

Con scroll, la escena se desplaza un 6 % con `animation-timeline: scroll()` dentro de
`@supports`. En táctil no hay parallax de puntero.

**Entrada.** Una vez por sesión de navegación: paisaje, niebla, contenido (`rise`) y logo.
Si el usuario vuelve a la portada desde otra página, el hero aparece quieto (lo decide
`HomeEntranceState` en la feature, con un `signal` de módulo, no con almacenamiento).

**Pausa.** `muAmbient` en `.hero` pone `data-ambient="paused"` cuando el hero sale de
pantalla o la pestaña se oculta; `motion.css` traduce eso a
`animation-play-state: paused`.

**Presupuesto.** Con el hero en pantalla durante 10 s en el perfil «celular de gama media»
de Playwright (CPU ×4): ninguna tarea larga de más de 50 ms después de la carga inicial y
ningún cuadro de más de 32 ms en el percentil 95. Si no se cumple, se recorta en este orden,
sin consultar: menos brasas (de 28 a 12) en pantallas de menos de 768 px, un solo rayo en
esas pantallas, y por último el desenfoque del aura pasa a una imagen pre-renderizada.

**LCP.** El paisaje es la única imagen con `preload`. La textura de alas, el SVG del aura y
el resto llegan después y tienen tamaño reservado.

**Sin arte.** El hero tiene que verse completo solo con el paisaje, el velo y el contenido.
Las capas 4 a 9 son opcionales y se activan con una constante de la feature
(`HERO_ART.wings`), para poder cambiar el arte sin tocar la lógica.

### 7.6 Cuenta regresiva

`mu-countdown` (`shared/ui`) recibe `remaining` y no sabe de fechas. Cada dígito es un
`mu-rolling-digit`: dos caras apiladas que se deslizan con `transform` en
`--mu-duration-quick`. Usa `font-variant-numeric: tabular-nums` y ancho fijo en `ch`.

Para lectores de pantalla: el contenedor es `role="timer"` con `aria-live="off"`, y un
texto aparte, oculto a la vista, con `aria-live="polite"`, se actualiza una vez por minuto
(«Faltan 46 días y 3 horas para la apertura»).

Al llegar a cero, `LaunchStore.phase()` pasa a `live` y la portada cambia de modo con la
transición de vista.

### 7.7 Transiciones entre páginas

`withViewTransitions()`. Tienen nombre de transición el logo del encabezado
(`view-transition-name: mu-logo`) y el título principal de cada página (`mu-page-title`).
El resto hace un fundido de `--mu-duration-quick`. En navegadores sin la API, la navegación
es instantánea.

---

## 8. Accesibilidad

Objetivo: WCAG 2.2 AA, verificado con axe en cada página y revisado a mano con teclado.

| Tema | Regla |
| --- | --- |
| Estructura | Un `<h1>` por página, encabezados sin saltos, regiones con `header`, `nav`, `main`, `footer` y `aria-label` cuando hay más de una del mismo tipo |
| Salto | Enlace «Saltar al contenido» como primer elemento enfocable |
| Foco | Siempre visible: contorno de 2 px en amatista con separación de 3 px (`:focus-visible`). Nunca `outline: none` sin reemplazo |
| Navegación | Al cambiar de ruta, el foco va al `<h1>` de la página (`tabindex="-1"`) y se anuncia el título con el `LiveAnnouncer` del CDK |
| Objetivos de toque | 44 × 44 px como mínimo; 24 × 24 px con separación para enlaces dentro de texto |
| Color | Ningún dato depende solo del color: el estado en línea lleva punto **y** texto; las categorías llevan nombre |
| Contraste | 4,5:1 en texto, 3:1 en texto de 24 px o más y en bordes de controles. Lo mide `scripts/check-contrast.ts` sobre los pares declarados en 05 |
| Tablas | `<table>` real con `<caption>`, `scope` en los encabezados. En celular la tabla pasa a lista con `role="list"` |
| Formularios | `<label>` visible, error enlazado con `aria-describedby`, `aria-invalid`, resumen de errores con foco al enviar |
| Regiones vivas | Estado del servidor en `aria-live="polite"`; errores de formulario en `role="alert"` |
| Diálogos y cajón | CDK Dialog y FocusTrap: foco atrapado, `Esc` cierra, el foco vuelve al disparador |
| Movimiento | §7.4 |
| Imágenes | Arte decorativo con `alt=""` y `aria-hidden`. Íconos de items con `alt` = nombre del item |
| Idioma | `<html lang="es-AR">`; los nombres en inglés del juego llevan `lang="en"` solo si son frases |
| Zoom | La página funciona al 200 % y con texto a 320 px de ancho sin desplazamiento horizontal |

El CDK se usa por sus primitivas (`a11y`, `dialog`, `overlay`, `listbox`, `menu`), sin
estilos. Angular Aria es la alternativa estable desde la v22: se evalúa en W2a para pestañas
y acordeón, y si se adopta queda en el ADR 0017.

---

## 9. Idioma y formato

El sitio sale en un solo idioma, español rioplatense (`es-AR`). Aun así:

- Las plantillas marcan sus textos con el atributo `i18n` y el código usa `$localize`. Hoy no
  hay archivos de traducción: el costo es casi nulo y deja lista la extracción si mañana se
  agrega portugués o inglés (ADR 0029). ESLint lo exige.
- Fechas, horas y números se formatean con `Intl` por medio de las funciones de
  `shared/util/format/` (`formatDate`, `formatTime`,
  `formatNumber`, `formatRelative`, `formatBytes`). Ninguna plantilla usa `DatePipe` con un
  formato escrito a mano ni concatena unidades.
- Zona horaria: los horarios se muestran en la zona del jugador y, al lado, en la de
  Argentina (`America/Argentina/Buenos_Aires`). En el SSR no se conoce la zona del jugador:
  se renderiza la de Argentina y el navegador agrega la local al hidratar, en un elemento
  con espacio reservado.
- Los textos que vienen de la API ya vienen en español.
- Tono: voseo («Creá tu cuenta», «Descargá el cliente»), sin signos de exclamación en
  botones.

---

## 10. Presupuestos de rendimiento

| Medida | Límite | Dónde se mide |
| --- | --- | --- |
| LCP | < 2,5 s en celular con 4G, servido con HTTP/2 (decisión del usuario, 2026-12-02; ADR 0034) | Lighthouse CI |
| INP | < 200 ms | Lighthouse CI (TBT < 200 ms como aproximación) |
| CLS | < 0,05 | Lighthouse CI y `e2e/perf` |
| JavaScript inicial | < 170 KB comprimido | Lighthouse CI (`resource-summary`) |
| CSS inicial | < 30 KB comprimido | Lighthouse CI |
| Trozo lazy | < 60 KB comprimido con gzip | `npm run budgets` (`tools/check-chunk-budgets.ts`), dentro de `verify` |
| Tareas largas en animación | Ninguna de más de 50 ms | `e2e/perf` (`long-tasks.ts`), con `--workers=1` y la máquina libre |
| Lighthouse | ≥ 95 en las cuatro categorías | Lighthouse CI |

Dependencias de ejecución permitidas en el bundle inicial: Angular, `@angular/cdk` (solo lo
usado) y `@ngrx/signals`. `zod` entra solo en el trozo de `register`; `minisearch`, solo en
el de `search`. Cualquier otra dependencia de ejecución necesita un ADR.
