# 0035 · `/registro` se sirve siempre con su propio documento

- **Estado:** Aceptada
- **Fecha:** 2026-12-02
- **Origen:** Registro con Turnstile y CSP por ruta

## En dos frases

Solo `/registro` admite a Cloudflare en la CSP, y la política es del documento. Quien llega
navegando desde otra página hace una carga completa de `/registro`.

## Contexto y problema

Dentro de la aplicación, al navegar, valía la CSP del documento de origen (`frame-src 'none'`) y
el desafío quedaba bloqueado.

## Opciones consideradas

1. Admitir a Cloudflare en todas las rutas.
2. Enlazar `/registro` siempre con `href` plano.
3. Una guarda que pide el documento cuando el cargado no sirve.

## Decisión

La opción 3: la guarda `ownDocument` de las rutas del registro. La política no se relaja.

## Consecuencias

- **Bueno:** el resto del sitio sigue sin terceros.
- **Malo:** esa navegación pierde la transición y repite la carga.

## Cómo se verifica

las pruebas de la guarda, `e2e/pages/register.spec.ts` y `e2e/security/csp.spec.ts`.
