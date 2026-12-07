# shared/motion

El único motor de movimiento y lo que necesita un reloj fuera de `Clock`:

| Pieza              | Qué hace                                                                      |
| ------------------ | ----------------------------------------------------------------------------- |
| `MotionService`    | Decide cuánto puede moverse el sitio y aplica cambios con transición de vista |
| `muAmbient`        | Pausa las animaciones continuas fuera de pantalla                             |
| `muParallaxScene`  | Parallax con el puntero, en un solo `requestAnimationFrame`                   |
| `injectMediaQuery` | Una media query como `signal`; el servidor responde `false`                   |
| `PausableTimeout`  | La cuenta regresiva que se detiene y sigue (los avisos)                       |

Los keyframes y el apagado por movimiento reducido están en `src/styles/motion.css`. Reglas:
[02-frontend.md §7](../../../../../docs/architecture/02-frontend.md#7-sistema-de-movimiento).

**Depende de:** `shared/util`. **Se prueba** con `npm test`, `e2e/pages/kit-motion.spec.ts` y,
con la máquina libre, `npm run e2e:perf`.
