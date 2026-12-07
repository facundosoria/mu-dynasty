# 0017 · CSS propio por capas con tokens de Style Dictionary; CDK solo para accesibilidad

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

El tema se escribe en CSS nativo, ordenado con `@layer` y alimentado por tokens que Style
Dictionary genera desde un JSON. No hay kit de interfaz: del CDK de Angular se usan solo las
primitivas de accesibilidad, sin estilos.

## Contexto y problema

Umbra es un tema propio: cortes diagonales, sin esquinas redondeadas, brillos interiores. Un
kit como Material obligaría a pelear contra sus estilos y sumaría peso.

## Opciones consideradas

1. Angular Material con tema.
2. Tailwind.
3. CSS nativo con tokens, capas y container queries.

## Decisión

La opción 3. Tokens en formato DTCG con dos niveles (primitivos y semánticos); los
componentes usan solo los semánticos. Orden de capas: `tokens, reset, base, motion,
components, utilities`. Si W2a adopta Angular Aria para pestañas o acordeón, lo anota acá.

### Nota del 2026-11-30: dos bordes según qué identifica el control

La medición mostró que `border.strong` (alfa 0,28) da 1,67:1 y `border.neutral` (0,40) daba
2,93:1. El usuario decidió: `neutral` sube a 0,41 (3,03:1); `strong` queda como en el diseño
para lo que se reconoce por su texto; y nace `border.control` (0,52, 3,04:1) para los
controles que solo se reconocen por su borde (WCAG 1.4.11). Subir `strong` se descartó porque
cambiaba a la vista las casillas y los botones discretos del diseño aprobado.

## Consecuencias

- **Bueno:** CSS inicial de menos de 30 KB; una utilidad siempre le gana a un componente sin
  `!important`; cambiar un color es cambiar un JSON.
- **Malo:** cada componente se escribe y se prueba a mano; el contraste hay que medirlo
  nosotros.

## Cómo se verifica

Stylelint prohíbe colores literales y tokens primitivos fuera de `tokens/`.
`scripts/check-contrast.ts` mide los pares declarados. Presupuesto de CSS en Lighthouse CI.
