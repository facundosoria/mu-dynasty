# OWASP ASVS 5.0, nivel 2

Sale de [06-seguridad.md](../architecture/06-seguridad.md) §16. **Implementado** quiere decir
construido y comprobado, con el archivo o la prueba que lo demuestra; todo lo demás está
pendiente aunque el diseño ya esté. El desglose requisito por requisito se completa a medida que
las unidades se integran y se cierra en F7: acá no se citan números de requisito sin haberlos
revisado contra el texto del estándar.

## Capítulos

| Capítulo | Aplica | Control principal | Unidad | Estado |
| --- | --- | --- | --- | --- |
| V1 Codificación y saneamiento | Sí | Escape de Angular; un solo `[innerHTML]`; Markdown saneado; SQL constante | W2a, W3a, W3b | Parcial (escape del SSR) |
| V2 Validación y lógica de negocio | Sí | Contrato → Zod y Bean Validation; límites; idempotencia | W3c, W4f | Pendiente |
| V3 Seguridad del frontend web | Sí | CSP con nonce, Trusted Types, encabezados, sin terceros ni cookies | W1c | Implementado, salvo HSTS (F8) |
| V4 API y servicios web | Sí | Solo JSON, ProblemDetail, Fetch Metadata y `Origin`, sin CORS | W1b | Pendiente |
| V5 Manejo de archivos | No | El sitio no recibe ni sirve archivos de usuarios | W3b | — |
| V6 Autenticación | Parcial | Solo el alta de credenciales; desviación del largo documentada | W3c, W4f | Pendiente |
| V7 Gestión de sesiones | No | Sin sesiones ni cookies | Fase 9 | — |
| V8 Autorización | Parcial | Mínimo privilegio entre servicios; `denyAll` | W1b, W3a, W3c | Pendiente |
| V9 Tokens autocontenidos | No | No hay tokens | — | — |
| V10 OAuth y OIDC | No | No hay inicio de sesión federado | — | — |
| V11 Criptografía | Parcial | Nonce y marcador con el generador del sistema; sin criptografía propia | W1c, W3c | Implementado lo del front |
| V12 Comunicación segura | Sí | TLS y HSTS; `https` saliente; red interna | F8 | Pendiente (red interna ya aislada en el compose de la Etapa A) |
| V13 Configuración | Sí | Secretos como archivos, contenedores endurecidos, dependencias escaneadas, SBOM | W1b, W1c, F8 | Parcial |
| V14 Protección de datos | Sí | Sin datos personales persistidos ni en logs | W3c | Parcial (logs del front y de nginx) |
| V15 Arquitectura y código seguro | Sí | Modelo de amenazas, límites verificados, dependencias mínimas | W1, W1b | Parcial |
| V16 Registro y errores | Sí | Eventos de seguridad, un manejador de errores, falla cerrada | W1b, W3c, F7 | Parcial (falla cerrada de la CSP) |
| V17 WebRTC | No | No se usa | — | — |

Fuera del nivel 2 por decisión, como riesgo aceptado: el largo de las contraseñas y el email sin
verificar (V6).

## Controles implementados

Rutas desde `web/`. Las pruebas `e2e/security` corren con `npm run e2e:security` (servidor
Node) y con `playwright.compose.config.ts` (detrás de nginx).

| Capítulo | Control | Evidencia |
| --- | --- | --- |
| V1 | Los textos hostiles de la API salen como texto, también en el estado transferido | `frontend/e2e/security/csp.spec.ts` («hostile data»), escenario `xss` |
| V3 | CSP con nonce nuevo por respuesta y `strict-dynamic`, sin `unsafe-inline` ni `unsafe-eval` | `frontend/src/server/csp.spec.ts`, `html-response.spec.ts`, `e2e/security/csp.spec.ts` |
| V3 | Un script inyectado sin nonce no corre; cero violaciones en las rutas actuales, en Chromium, Firefox y WebKit | `e2e/security/csp.spec.ts` |
| V3 | Trusted Types exigido, sin `angular#unsafe-bypass` | `frontend/src/server/csp.ts`, `e2e/security/csp.spec.ts` |
| V3 | `frame-ancestors 'none'`, `X-Frame-Options`, `nosniff`, `Referrer-Policy`, `Permissions-Policy`, COOP, CORP; una sola vez cada uno; sin `Set-Cookie` ni CORS | `e2e/security/headers.spec.ts`, `deploy/smoke.ps1` |
| V3 | Sin service worker | `e2e/security/headers.spec.ts` |
| V11 | Nonce de 16 bytes y marcador de 32 bytes por build, de `crypto.randomBytes` | `frontend/src/server/csp.spec.ts`, `startup.spec.ts` |
| V13 | El servidor no arranca sin marcador; `production` no arranca sin hosts permitidos | `frontend/src/server/startup.spec.ts` |
| V13 | Contenedores sin root, solo lectura, sin capacidades, `no-new-privileges`, con límites; solo nginx publica un puerto | `deploy/compose.mock.yaml`, `deploy/smoke.ps1` |
| V13 | Imágenes sin vulnerabilidades altas ni críticas con arreglo | Trivy: job `images` de `web-security.yml` |
| V13 | Secretos, análisis estático, dependencias, licencias, SBOM y workflows en la CI | `.github/workflows/web-security.yml` (todavía no corrió en GitHub) |
| V13 | Imagen firmada y con procedencia | `.github/workflows/web-release.yml` (manual; nunca se ejecutó) |
| V14, V16 | Los logs de nginx truncan la IP y no guardan consulta ni `Referer`; los informes de CSP no llevan datos personales | `deploy/nginx/nginx.conf`, `frontend/src/server/csp-report.spec.ts` |
| V16 | Una respuesta que conserve el marcador se corta con 500 | `frontend/src/server/html-response.spec.ts` |
