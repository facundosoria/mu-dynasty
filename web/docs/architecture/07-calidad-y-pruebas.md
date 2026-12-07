# 07 · Calidad y pruebas

Qué se prueba, con qué herramienta, con qué umbral y cuándo corre. Un umbral que no rompe la
CI no es un umbral: todos los de este documento hacen fallar el build.

---

## 1. Pirámide

```mermaid
flowchart TB
  e2e[e2e, accesibilidad, visuales, rendimiento<br/>pocas, lentas, contra el servidor de mocks]
  comp[Componentes y contrato<br/>bastantes, rápidas]
  unit[Unitarias de funciones puras y stores<br/>muchas, instantáneas]
  e2e --> comp --> unit
```

### 1.1 Front (Etapa A)

| Nivel | Qué se prueba | Con qué | Dónde vive | Cantidad aprox. |
| --- | --- | --- | --- | --- |
| Unitarias | Funciones puras (`shared/util`, `features/wiki/domain`), códecs de `queryParam`, `toViewState`, mensajes de error, stores | Vitest | Junto al archivo: `*.spec.ts` | 400 a 600 |
| Equivalencia de la wiki | Cada item × nivel +0 a +15 × opciones contra los valores del `stats.js` actual | Vitest + archivo de valores esperados | `features/wiki/domain/__golden__/` | 1 prueba parametrizada, unos 40.000 casos |
| Componentes | Render, estados, teclado y ARIA de cada componente de `shared/ui`, `widgets` y `layout`; páginas con datos falsos | Vitest + Testing Library de Angular | Junto al componente | 250 a 350 |
| Contrato del mock | Cada operación en cada escenario responde algo que valida contra el esquema Zod generado | Vitest + `msw/node` | `mocks/contract.spec.ts` | 1 prueba parametrizada (19 operaciones × 12 escenarios) |
| Límites | Cada regla de capas falla cuando debe | Vitest + API de ESLint | `tools/boundaries.spec.ts` | 6 |
| e2e | Recorridos: ver la apertura, registrarse, encontrar la descarga, leer una nota, filtrar el ranking, buscar un item, simular +0 a +15 | Playwright (Chromium, Firefox, WebKit) | `e2e/smoke/`, `e2e/pages/` | 40 a 60 |
| Accesibilidad | Cada página en sus escenarios clave, sin violaciones | Playwright + `@axe-core/playwright` | `e2e/a11y/` | 1 por página y escenario (unas 35) |
| Visuales | `/_kit` y cada página en 360, 390, 768, 1024, 1440 y 1920 px | Playwright `toHaveScreenshot` | `e2e/visual/` | Unas 120 capturas |
| Rendimiento | Tareas largas con el hero en pantalla, CLS al cargar y al hidratar, presupuestos | Playwright + `PerformanceObserver`; Lighthouse CI | `e2e/perf/`, `lighthouserc.json` | 8 a 10 |
| Mutación | Que las pruebas detecten cambios reales | Stryker | `stryker.config.mjs` | `features/wiki/domain`, `shared/util`, `core` |

### 1.2 Back (Etapa B)

| Nivel | Qué se prueba | Con qué | Dónde vive |
| --- | --- | --- | --- |
| Unitarias | `domain` y `application` de cada módulo, sin Spring | JUnit 5 + AssertJ | `src/test/java/.../<módulo>/` |
| Persistencia | Las vistas `web.ranking_*` y los adaptadores con `JdbcClient`, contra PostgreSQL real con el esquema de OpenMU y el rol `web_readonly` | Testcontainers | `<módulo>/infrastructure/persistence/` |
| Cliente del juego | El adaptador de la API Website: 201, 409, 400, tiempo agotado, 5xx | WireMock | `gameserver/` |
| Web | Controladores, validación, ProblemDetail, encabezados de caché | `MockMvcTester` | `<módulo>/infrastructure/web/` |
| Módulos | Ningún módulo entra a los internos de otro | Spring Modulith `verify()` | `architecture/ModularityTests` |
| Arquitectura | Reglas del hexágono | ArchUnit | `architecture/ArchitectureRulesTest` |
| Contrato | El OpenAPI de springdoc es igual a `web/api/openapi.yaml` | springdoc + `oasdiff` | `architecture/ContractTest` |
| Abuso | Repetidos, ráfagas, nombres inválidos, idempotencia | JUnit 5 + WireMock | `accounts/` |
| Mutación | `domain` y `application` | PIT | `build.gradle.kts` |

---

## 2. Umbrales

| Medida | Umbral | Herramienta |
| --- | --- | --- |
| Cobertura de líneas y ramas del código nuevo | ≥ 80 % | Vitest (v8), JaCoCo, Sonar |
| Cobertura de dominio (`features/wiki/domain`, `shared/util`, `domain` del back) | ≥ 90 % | Ídem |
| Mutación | ≥ 70 % | Stryker, PIT |
| Duplicación | ≤ 2 % | jscpd (TS, HTML, CSS), PMD CPD (Java) |
| Violaciones de axe | 0 | `@axe-core/playwright` |
| Lighthouse | ≥ 95 en las cuatro categorías | Lighthouse CI |
| Presupuestos de rendimiento | Los de `02-frontend.md` §10 | Lighthouse CI, `angular.json`, `e2e/perf` |
| Contraste | Los pares de `05-sistema-de-diseno.md` §1.4 | `scripts/check-contrast.ts` |
| Diferencia visual | ≤ 0,1 % de píxeles | Playwright |
| Avisos de lint, tipos y Stylelint | 0 (`--max-warnings 0`) | ESLint, `tsc`, Stylelint |

`.jscpd.json`, listo para copiar:

```json
{
  "threshold": 2,
  "minTokens": 50,
  "minLines": 6,
  "format": ["typescript", "markup", "css"],
  "path": ["src", "mocks", "scripts", "e2e"],
  "ignore": [
    "**/generated/**",
    "**/*.generated.*",
    "**/__golden__/**",
    "**/*.spec.ts",
    "e2e/visual/**"
  ],
  "reporters": ["console", "json"],
  "output": "reports/jscpd",
  "absolute": false,
  "gitignore": true
}
```

Las pruebas quedan fuera del cálculo, pero no de la regla: los datos repetidos van a
fábricas (§5.3).

### 2.1 Quality gate de SonarQube (Community Build)

Sobre el **código nuevo**:

| Condición | Valor |
| --- | --- |
| Cobertura | ≥ 80 % |
| Líneas duplicadas | ≤ 2 % |
| Calificación de mantenibilidad | A |
| Calificación de fiabilidad | A |
| Calificación de seguridad | A |
| *Security hotspots* revisados | 100 % |
| Incidencias nuevas de severidad alta o bloqueante | 0 |

Se excluye de análisis y de duplicación lo generado (`**/generated/**`,
`**/*.generated.*`), los valores esperados de la wiki y las capturas.

---

## 3. Cuándo corre cada cosa

### 3.1 En cada PR hacia `tema/web` (`web-ci.yml`)

| Job | Comandos | ¿Bloquea? | Duración esperada |
| --- | --- | --- | --- |
| `contract` | `npm run api:lint`; `oasdiff breaking` contra `tema/web` | Sí | < 1 min |
| `lint` | `npm run lint`; `npm run lint:css`; `npm run format:check`; `git ls-files --eol -- web` sin `w/mixed` | Sí | 2 min |
| `types` | `npm run generate`; `npm run typecheck` | Sí | 1 min |
| `unit` | `npm run test:ci` (unitarias, componentes, contrato del mock, límites, cobertura) | Sí | 3 min |
| `build` | `npm run build` (con presupuestos de `angular.json`) | Sí | 3 min |
| `duplication` | `npm run dup` (jscpd) | Sí | < 1 min |
| `e2e` | `npm run e2e -- --project=chromium` (smoke, páginas y accesibilidad) | Sí | 6 min |
| `visual` | `npm run e2e:visual -- --project=chromium` | Sí | 4 min |
| `lighthouse` | `npx lhci autorun` (celular y escritorio; portada y una página interior) | Sí | 4 min |
| `sonar` | Análisis + quality gate | Sí | 3 min |
| `security` (`web-security.yml`) | Gitleaks, OSV-Scanner, Semgrep | Sí | 3 min |
| `backend` (Etapa B) | `./gradlew check` (unitarias, Testcontainers, ArchUnit, Modulith, contrato, CPD, JaCoCo) | Sí | 8 min |

### 3.2 Solo al integrar en `tema/web`

| Job | Comandos | ¿Bloquea? |
| --- | --- | --- |
| `e2e-all` | `npm run e2e` en Chromium, Firefox y WebKit | Sí |
| `visual-all` | Capturas en los tres motores | Informa |
| `codeql` | CodeQL de TypeScript y Java | Sí |
| `image` | Build de imágenes, Trivy, SBOM CycloneDX | Sí |
| `zap-baseline` (Etapa B) | ZAP *baseline* contra el compose | Sí |

### 3.3 De noche

| Job | Comandos | ¿Bloquea? |
| --- | --- | --- |
| `mutation` | `npm run mutation` (Stryker); `./gradlew pitest` | Marca la rama en rojo; se corrige antes de la próxima integración |
| `dependency-review` | OSV-Scanner completo; Renovate | Informa |
| `e2e-perf` | `e2e/perf` con CPU ×4 y red 4G | Marca la rama en rojo |

`npm run mutation` corre los tres paquetes uno tras otro (`tools/mutation.ts`, ADR 0036);
`npm run mutation core` corre uno solo. `e2e:perf` usa un solo worker: sus pruebas no compiten
entre sí.

La mutación no corre en cada PR porque tarda. La unidad que toca `features/wiki/domain`,
`shared/util` o `core` la corre a mano antes de entregar y pega el resultado en su informe.

---

## 4. El gate local de cada worker

Antes de entregar una unidad se corren dos comandos, desde `web/frontend/`:

```text
npm run verify     # api:lint + generate + lint + lint:css + format:check + typecheck + test:ci + build + dup
npm run e2e        # Playwright contra el servidor de mocks (Chromium)
```

Cada unidad filtra sus pruebas e2e con su etiqueta: `npm run e2e -- --grep "@w4b"`.

Scripts de `package.json`:

```json
{
  "lint": "eslint . --max-warnings 0",
  "lint:css": "stylelint \"src/**/*.css\" --max-warnings 0",
  "format:check": "prettier --check .",
  "typecheck": "tsc -p tsconfig.app.json --noEmit && tsc -p tsconfig.spec.json --noEmit && tsc -p tsconfig.tools.json --noEmit",
  "test": "ng test",
  "test:ci": "ng test --no-watch --coverage",
  "dup": "jscpd --config .jscpd.json",
  "e2e": "playwright test e2e/smoke e2e/pages --project=chromium",
  "e2e:all": "playwright test e2e/smoke e2e/pages",
  "e2e:a11y": "playwright test e2e/a11y --project=chromium",
  "e2e:visual": "playwright test e2e/visual --project=chromium",
  "e2e:perf": "playwright test e2e/perf --project=chromium --workers=1",
  "e2e:security": "playwright test e2e/security --project=chromium",
  "lhci": "lhci autorun",
  "mutation": "tsx tools/mutation.ts",
  "verify": "npm run api:lint && npm run generate && npm run lint && npm run lint:css && npm run format:check && npm run typecheck && npm run test:ci && npm run build && npm run dup"
}
```

Los scripts `api:lint`, `api:generate`, `tokens:build`, `wiki:sync` y `generate` están en
`02-frontend.md` §3.1. `start` levanta el servidor de mocks y `ng serve`.

`npm run e2e` levanta solo el servidor de mocks y el front (`webServer` de
`playwright.config.ts`). Un `verify` o un `e2e` en rojo es una unidad **no terminada**; no se
entrega con «falla algo que no es mío» sin haberlo mostrado en el informe con la salida.

---

## 5. Reglas de prueba

### 5.1 Qué no se prueba

- Código generado (cliente de Orval, tokens, esquemas).
- Plantillas triviales: un componente que solo proyecta contenido se cubre con su captura
  de `/_kit`.
- Detalles de implementación: nombres de clases CSS, orden de llamadas internas, señales
  privadas.
- Angular, el CDK o NgRx.

### 5.2 Cómo se escribe una prueba

- **Nombre:** una frase que dice el comportamiento, en inglés:
  `it('keeps the previous content on screen while reloading')`. El `describe` nombra la
  unidad. Nada de `should work` ni de nombres de método.
- **Estructura:** preparar, actuar, verificar; una sola razón para fallar.
- **Componentes:** se consultan por rol y nombre accesible (`getByRole('button', { name })`),
  como lo haría un usuario. `data-testid` solo si no hay rol posible.
- **HTTP en unitarias:** `provideHttpClientTesting()`. Los handlers de MSW se usan en la
  prueba de contrato y en e2e, no para cada componente.
- **e2e:** el fixture `scenario` (`e2e/fixtures/scenario.ts`) pone la cookie `mu_scenario`
  antes de navegar. Cada spec declara su escenario; ninguno depende del que dejó otro.

```ts
test.use({ scenario: 'live' });

test('shows the players online in the hero', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('status', { name: /servidor/i })).toContainText('184');
});
```

### 5.3 Datos de prueba

- Fábricas tipadas con los modelos generados, en `src/testing/factories/` (front) y
  `src/test/java/.../testing/` (back): `aNewsSummary({ featured: true })`,
  `aCharacterRankEntry({ rank: 3 })`. Devuelven un objeto válido y aceptan un parcial.
- **Nunca** el mismo objeto literal copiado en dos pruebas.
- Los fixtures del mock (`mocks/fixtures/`) usan las mismas fábricas: hay una sola
  definición de «una noticia de ejemplo».
- Nada de datos reales de jugadores.

### 5.4 Estabilidad

- Sin esperas fijas (`waitForTimeout`, `sleep`). Se espera una condición.
- El tiempo se inyecta: `Clock` en el front (con un reloj falso en las pruebas) y
  `java.time.Clock` en el back. Ninguna prueba depende de la fecha en que corre.
- En e2e, el servidor de mocks fija `serverTime` por escenario.
- Las capturas se toman con `data-motion="reduced"` y con las fuentes cargadas
  (`document.fonts.ready`), para que no dependan de un cuadro de animación.
- Una prueba inestable se arregla o se borra el mismo día; no se marca `skip` ni se le suben
  los reintentos. Reintentos en la CI: 1, solo en e2e, y un reintento que pasa queda
  informado.
- Las pruebas no comparten estado y corren en paralelo.

### 5.5 Capturas de referencia

Se versionan en `e2e/visual/`. Se regeneran solo cuando el cambio visual es intencional
(`npm run e2e:visual -- --update-snapshots`), en el contenedor de Playwright de la CI para
que no dependan de la máquina, y el informe de la unidad lista cuáles cambiaron y por qué.

---

## 6. Qué revisa el validador

El validador lee el diff contra el brief y verifica:

1. Que `npm run verify` y `npm run e2e` pasen en su propia copia, no en la del worker.
2. Que cada criterio de aceptación del brief tenga una prueba que lo cubra.
3. Que no haya ninguno de los olores de `08-convenciones.md` §10.
4. Que las capturas de 1440 px y 390 px coincidan con el diseño aprobado donde hay diseño.
5. Que el informe del worker diga la verdad: comandos corridos, resultados y lo que quedó
   sin verificar.

Rechaza con motivos concretos (archivo, línea, regla) y la unidad vuelve al worker.
