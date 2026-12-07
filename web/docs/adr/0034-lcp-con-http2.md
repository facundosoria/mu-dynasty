# 0034 · El LCP se mide con HTTP/2 y su límite es 2,5 s

- **Estado:** Aceptada
- **Fecha:** 2026-12-02
- **Origen:** Decisión del usuario, 2026-12-02; cambia el límite del plan

## En dos frases

El LCP de la portada en celular simulado se mide sirviendo con HTTP/2, como el sitio real, y el
límite pasa de 2,0 a 2,5 s, el umbral «bueno» de Core Web Vitals.

## Contexto y problema

Con HTTP/1.1 y la red simulada, la imagen del paisaje no bajaba de 2,0 s ni sin JavaScript: el
número lo ponía el protocolo del banco de pruebas, no la página.

## Opciones consideradas

1. Dejar el límite y la medición roja.
2. Bajar la aserción a aviso.
3. Medir con HTTP/2 y límite de 2,5 s.

## Decisión

La opción 3, por decisión del usuario.

## Consecuencias

- **Bueno:** la medición representa el despliegue y sigue rompiendo la CI.
- **Malo:** el objetivo es menos exigente que el original.

## Cómo se verifica

`npm run lhci` (`lighthouserc.json`).
