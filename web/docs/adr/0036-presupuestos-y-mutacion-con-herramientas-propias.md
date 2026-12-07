# 0036 · Presupuesto de los trozos y mutación con un guion propio

- **Estado:** Aceptada
- **Fecha:** 2026-12-03
- **Origen:** Opciones de herramienta que no existían como pedía la arquitectura

## En dos frases

El límite por trozo perezoso lo controla un guion sobre las estadísticas del build, y la
mutación corre por paquete, cada uno con el comando más angosto que ejecuta sus pruebas.

## Contexto y problema

Los `budgets` de Angular no expresan «cada trozo perezoso, comprimido». Stryker no tiene un
ejecutor para el builder de pruebas de Angular: arranca un comando entero por mutante.

## Opciones consideradas

1. `angular.json` (`budgets`) y una sola corrida de mutación con `ng test`.
2. Guiones propios: `tools/check-chunk-budgets.ts` y `tools/mutation.ts`.

## Decisión

La opción 2. `shared/util` y el dominio de la wiki corren con Vitest solo; `core`, con el builder
y solo sus pruebas. Cada paquete tiene su umbral de 70 %.

## Consecuencias

- **Bueno:** los límites se miden como dice la arquitectura y la mutación termina en un tiempo usable.
- **Malo:** dos guiones que mantener; en `core` no cuentan las pruebas de otras capas.

## Cómo se verifica

`npm run verify` (presupuestos) y `npm run mutation`.
