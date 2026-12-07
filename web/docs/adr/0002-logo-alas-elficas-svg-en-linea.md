# 0002 · Logo «Alas Élficas» como SVG en línea

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** D2 del plan

## En dos frases

El logo es el concepto «Alas Élficas» y se muestra siempre como SVG en línea, con el texto
pasado a curvas. Se puede animar con CSS, no depende de fuentes y no necesita trucos de
mezcla sobre un JPG.

## Contexto y problema

El logo anterior era un JPG generado, con fondo negro, que solo funcionaba con
`mix-blend-mode: screen` sobre fondos oscuros y no se podía animar ni escalar.

## Opciones consideradas

1. Seguir con el JPG y `mix-blend-mode`.
2. SVG como `<img>`.
3. SVG en línea, en un componente `Logo` con variantes.

## Decisión

La opción 3. Cinco archivos fuente en `arte/logo/` (completo, horizontal, emblema, mono y
favicon), generados por `generar_logo.py`. El componente `mu-logo` los incluye con las
variantes `full`, `horizontal`, `emblem` y `mono`.

## Consecuencias

- **Bueno:** nítido a cualquier tamaño; las alas «respiran» con CSS; el `mono` toma
  `currentColor`; no se cargan Cinzel Decorative ni Marcellus SC.
- **Malo:** el SVG viaja en el HTML de cada página (unos pocos KB); los `id` de los
  degradados tienen que ser únicos si hay dos logos en la misma página.

## Cómo se verifica

Prueba del componente con dos instancias y `id` distintos; captura de `/_kit`; con
movimiento reducido el logo queda quieto.
