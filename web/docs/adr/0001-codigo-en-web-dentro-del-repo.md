# 0001 · Código en `web/` dentro del repositorio del proyecto

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** D1 del plan

## En dos frases

La web vive en la carpeta `web/` del repositorio `<cuenta>/<repo>`, al lado de
`OpenMU/` y `MuMain/`. Así el contrato, los datos de la wiki y la integración con el juego se
versionan juntos, y no hace falta autorizar un repositorio nuevo.

## Contexto y problema

La web lee datos que genera el propio proyecto (`docs/wiki/data/wiki-data.json`, los íconos
de items) y se integra con OpenMU. Además tiene que servir como pieza de portfolio.

## Opciones consideradas

1. Carpeta `web/` en el repositorio del proyecto.
2. Repositorio propio y público (`mu-dynasty-web`).

## Decisión

La opción 1. El repositorio aparte queda como alternativa si el usuario quiere mostrar la
web sin exponer el resto: `web/` no importa nada de afuera salvo dos archivos que copia en el
build, así que extraerla es mecánico.

## Consecuencias

- **Bueno:** un solo historial; los cambios de datos y de web van en el mismo commit; no se
  toca la regla de publicación.
- **Malo:** un entrevistador ve también el servidor y el cliente; los workflows tienen que
  ir en la raíz del repo con filtro `web/**`, no dentro de `web/`.

## Cómo se verifica

`web-ci.yml` solo se dispara con cambios en `web/**`. Ningún archivo de `web/` importa rutas
de `OpenMU/` o `MuMain/` fuera de `scripts/sync-wiki-data.ts` y del montaje de íconos de
nginx.
