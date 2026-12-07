# 0003 · Entrada animada del hero en lugar del video del logo

- **Estado:** Aceptada (el diseño aprobado ya la incluye)
- **Fecha:** 2026-11-30
- **Origen:** D3 del plan

## En dos frases

El video del logo se descarta y la entrada del hero se anima en la propia web, con CSS y
SVG. Pesa mucho menos, se adapta a cualquier pantalla y respeta «reducir movimiento».

## Contexto y problema

Existía un video del logo con brasas rojas, fuera de la paleta Umbra. Había que reexportarlo
o reemplazarlo. La portada aprobada (`Apertura.dc.html`) ya resuelve la entrada con
animaciones.

## Opciones consideradas

1. Reexportar el video en violeta y plata.
2. Animar la entrada en la web.

## Decisión

La opción 2: paisaje, niebla, contenido que sube 24 px y logo, en un segundo, una sola vez
por sesión de navegación.

## Consecuencias

- **Bueno:** ningún archivo de video en el LCP; una sola fuente del logo (ADR 0002); la
  animación se apaga con una regla.
- **Malo:** menos «cinematográfico» que un video; cualquier cambio de la entrada es trabajo
  de front, no de edición.

## Cómo se verifica

`e2e/perf`: LCP y tareas largas con el hero en pantalla. `e2e/visual` con
`data-motion="reduced"`: el hero aparece completo y quieto.
