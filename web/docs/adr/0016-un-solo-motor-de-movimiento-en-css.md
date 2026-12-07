# 0016 · Un solo motor de movimiento en CSS; se descarta el canvas en un worker

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (cambia el plan §4.6)

## En dos frases

Todas las animaciones son CSS sobre `transform` y `opacity`, con tokens compartidos;
JavaScript solo lee el puntero, pausa lo que no se ve y resuelve la preferencia de
movimiento. El canvas en un Web Worker del plan se elimina porque el diseño aprobado no
tiene ningún canvas.

## Contexto y problema

En `Apertura.dc.html` las alas, el fuego, los rayos y la niebla son SVG y CSS. Un segundo
motor con OffscreenCanvas sería código que nadie pidió, no existe en el SSR y duplica la
lógica de pausa y de movimiento reducido.

## Opciones consideradas

1. CSS + canvas en un worker para partículas.
2. Una biblioteca de animación en JavaScript.
3. Solo CSS, con tres piezas chicas de TypeScript.

## Decisión

La opción 3. Las lenguas y las brasas son elementos HTML con animación compuesta por la GPU,
no hijos de un SVG con filtro. Los rayos quedan en SVG por `stroke-dashoffset`.

## Consecuencias

- **Bueno:** un solo interruptor apaga todo; nada de animación en el bundle; funciona antes
  de que cargue JavaScript.
- **Malo:** unas 40 capas chicas en el hero; si el presupuesto no da en celulares hay un
  orden de recorte ya definido.

## Cómo se verifica

`e2e/perf/long-tasks.spec.ts` con CPU ×4: ninguna tarea de más de 50 ms con el hero en
pantalla. ESLint prohíbe `setInterval` y `requestAnimationFrame` fuera de `shared/motion`.
