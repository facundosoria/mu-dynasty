# 0014 · Capas del front con límites verificados por ESLint, y una capa `widgets`

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (amplía el plan §3.2)

## En dos frases

El front tiene capas con dependencias en un solo sentido y ESLint rompe el build si alguien
las cruza. Se agrega `widgets` para las piezas con dominio que usan varias pantallas, que es
lo que permite prohibir los imports entre features sin duplicar código.

## Contexto y problema

La portada muestra noticias, ranking y eventos, que son de otras features. Con solo `shared`
y `features`, o la portada importa otras features o cada una copia su tarjeta.

## Opciones consideradas

1. Permitir imports entre features.
2. Meter todo lo compartido en `shared/ui`, aunque conozca el dominio.
3. Una capa `widgets` entre `features` y `shared`.

## Decisión

La opción 3: `features → widgets → shared`. `widgets` recibe datos por `input()` y de
`data-access` solo importa tipos. Cada capa se usa por su `index.ts`.

## Consecuencias

- **Bueno:** cero duplicación sin acoplar features; `shared/ui` queda libre de dominio; los
  límites no dependen de la disciplina.
- **Malo:** una capa más para aprender; decidir entre `widgets` y la feature exige la regla
  «lo usan dos o más».

## Cómo se verifica

`eslint-plugin-boundaries` con las reglas de `02-frontend.md` §1.2, y
`tools/boundaries.spec.ts`, que prueba que cada regla falla cuando debe.
