# 0008 · Subtítulo «Reforge»

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** D8 del plan

## En dos frases

El servidor se llama «MU Dynasty · Reforge». «Reforge» nombra lo propio del servidor, el
refinamiento rehecho por tier de +0 a +15, y suena a relanzamiento.

## Contexto y problema

Hacía falta un subtítulo que distinguiera al servidor y que entrara en el logo.

## Opciones consideradas

1. Sin subtítulo.
2. «Reforge».

## Decisión

La opción 2. Forma parte del logo (ADR 0002) y del título de la portada.

## Consecuencias

- **Bueno:** el nombre ya cuenta la propuesta; es corto y no necesita traducción.
- **Malo:** ata la marca a una mecánica; si el refinamiento dejara de ser lo distintivo,
  habría que revisarlo.

## Cómo se verifica

El nombre accesible del logo es «MU Dynasty · Reforge». `MuTitleStrategy` usa ese texto en
la portada y « · MU Dynasty» como sufijo en el resto.
