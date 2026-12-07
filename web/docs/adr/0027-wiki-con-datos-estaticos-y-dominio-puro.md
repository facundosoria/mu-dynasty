# 0027 · La wiki usa datos estáticos versionados y un dominio en TypeScript puro

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Plan, Fase 5 (quita el módulo `wiki` del back)

## En dos frases

La wiki no pasa por la API: lee `wiki-data.json`, que ya genera el proyecto, como archivo
estático. Las fórmulas se portan a funciones puras de TypeScript y se prueban contra los
valores del JavaScript actual, item por item y nivel por nivel.

## Contexto y problema

La wiki actual es una SPA estática con rutas `#`, sin enlaces por item, y con lógica de
dominio mezclada con HTML. El plan preveía un módulo del back para servir los datos, que no
agregaría nada a un archivo de 342 KB.

## Opciones consideradas

1. Módulo `wiki` en el back.
2. Reescribir las fórmulas sin red de seguridad.
3. Archivo estático + dominio puro + pruebas de equivalencia.

## Decisión

La opción 3. `Build-WikiData.ps1` y el generador de íconos no cambian. Las funciones
reciben las tablas por parámetro, sin estado de módulo. Rutas reales:
`/wiki/items/<nombre>-<grupo>-<número>`, `/wiki/sets/<nombre>-<número>`, y redirección desde
los hashes viejos.

## Consecuencias

- **Bueno:** 700 páginas prerenderizadas con enlace propio; la lógica que estaba en `app.js`
  (filtros, agrupadores, cálculo del set) queda probada.
- **Malo:** los datos de la wiki cambian solo con un build; el archivo de valores esperados
  hay que regenerarlo si cambian las fórmulas del servidor.

## Cómo se verifica

Prueba de equivalencia (unos 40.000 casos) y Stryker ≥ 70 % en `features/wiki/domain`.
