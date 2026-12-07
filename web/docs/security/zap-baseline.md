# ZAP baseline

Corrida contra `deploy/compose.mock.yaml` con `zap-baseline.py -t http://nginx:8080 -m 2 -j`
(imagen `ghcr.io/zaproxy/zaproxy` fijada por digest en `web-security.yml`), el 2026-11-30 y,
en la validación del árbol con `shared/ui`, el 2026-12-01. La tabla es la de la segunda corrida.
La CI bloquea las alertas altas e informa el resto (`deploy/ci/gate.py zap`).

Resultado: 61 reglas pasan, **0 altas**, **1 media**, justificada abajo.

| Regla | Riesgo | Dónde | Justificación |
| --- | --- | --- | --- |
| 10055 CSP sin directivas que no heredan de `default-src` | Medio | `GET /api/` (404) | Es la página de error por defecto de Express en el **servidor de mocks**, que manda `default-src 'none'`. No tiene formularios, enlaces ni scripts. Ni nginx ni Node escriben la CSP de la API: en la Etapa B la pone Spring (`06` §6), que reemplaza al mock. Se pide a W1b incluir `form-action 'none'` y `base-uri 'none'` junto a `frame-ancestors 'none'` |
| 90004 `Cross-Origin-Embedder-Policy` ausente | Bajo | Páginas | Decisión de `06` §6: el marco de Turnstile no lo admite |
| 90004 `Cross-Origin-Resource-Policy` ausente | Bajo | `/api/*` | Lo pone Spring en la Etapa B; el mock no |
| 10010 Cookie sin `HttpOnly` | Bajo | `/api/launch` | `mu_launch_at`, que pone el **servidor de mocks** solo en el escenario `launch-imminent` (ZAP lo activa al recorrer el panel de escenarios). Recuerda cuándo termina la cuenta regresiva simulada: no es de sesión ni guarda un secreto. El sitio real no emite cookies (`06` §6) y el mock no llega a producción |
| 10110 Funciones de JavaScript peligrosas | Bajo | `main-*.js` | El texto `bypassSecurityTrustHtml(` es la definición del `DomSanitizer` de Angular. La aplicación no la llama (regla de Semgrep `mu-no-bypass-security-trust`), y sin la política `angular#unsafe-bypass` el navegador bloquearía su resultado |
| 10096 Marcas de tiempo | Bajo | `main-*.js` | Constantes numéricas del código compilado, no fechas |
| 10049, 10109 | Informativo | Varias | Políticas de caché y aplicación con JavaScript, las esperadas |

Alcance: el análisis es pasivo y el sitio todavía casi no tiene enlaces (páginas
provisorias), así que recorrió pocas rutas. La cobertura de todas las rutas la dan las pruebas
`e2e/security`. El análisis completo es de F7.
