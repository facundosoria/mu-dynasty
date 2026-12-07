# 0025 · Sin Nx: Angular CLI y Gradle, cada uno con su herramienta nativa

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

El front se maneja con Angular CLI y npm, y el back con Gradle; no hay una herramienta de
monorepo por encima. Con una sola aplicación de cada lado, Nx sumaría configuración sin
resolver ningún problema que tengamos.

## Contexto y problema

El plan dejaba abierta la opción `@nx/enforce-module-boundaries` para los límites. Eso
arrastra todo Nx.

## Opciones consideradas

1. Nx.
2. Angular CLI + `eslint-plugin-boundaries`, y Gradle.

## Decisión

La opción 2. Los límites del front se verifican con `eslint-plugin-boundaries`
(ADR 0014). Gradle usa Kotlin DSL y catálogo de versiones.

## Consecuencias

- **Bueno:** cualquiera que conozca Angular o Spring entra sin aprender otra herramienta;
  menos dependencias que actualizar.
- **Malo:** sin caché de tareas ni «afectados»; la CI corre todo el front en cada PR (unos
  minutos, aceptable a este tamaño).

## Cómo se verifica

No hay `nx.json`. `npm run verify` y `./gradlew check` son los dos únicos comandos de
verificación.
