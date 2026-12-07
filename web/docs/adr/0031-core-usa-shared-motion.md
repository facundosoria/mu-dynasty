# 0031 · `core` puede usar `shared/motion` para observar media queries

- **Estado:** Aceptada
- **Fecha:** 2026-12-03
- **Origen:** Cierre de la Etapa A (duplicación entre `core` y `shared/motion`)

## En dos frases

`ViewportService` y `MotionService` observaban una media query con el mismo código. Ahora está
una sola vez, en `shared/motion`, y `core` puede importar esa capa.

## Contexto y problema

`core` solo podía importar `shared/util`, que no admite nada de Angular, y `shared/motion` no
puede importar `core`. El bloque quedaba repetido.

## Opciones consideradas

1. Dejar la copia y justificarla.
2. Admitir Angular en `shared/util`.
3. Permitir `core` → `shared/motion`.

## Decisión

La opción 3. `injectMediaQuery()` vive en `shared/motion` y la flecha `core` → `motion` se
agrega a las reglas de límites. No hay ciclo: `shared/motion` solo usa `shared/util`.

## Consecuencias

- **Bueno:** la regla del servidor («responde falso») está escrita una sola vez, y `shared/util` sigue puro.
- **Malo:** `shared/motion` ofrece algo que no es movimiento.

## Cómo se verifica

ESLint (`eslint.config.js`), las pruebas de `MotionService` y `ViewportService`, y jscpd.
