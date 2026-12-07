# 0029 · Un solo idioma (es-AR), con marcas `i18n` desde el primer día

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

El sitio sale solo en español rioplatense, pero todos los textos llevan la marca `i18n` de
Angular y los formatos pasan por `Intl`. Hoy cuesta casi nada y deja lista la extracción si
mañana se suma portugués o inglés.

## Contexto y problema

La comunidad es de habla hispana, pero los servidores de MU suelen sumar jugadores de
Brasil. Agregar marcas después obliga a tocar todas las plantillas.

## Opciones consideradas

1. Textos sueltos, sin marcas.
2. Una biblioteca de traducción en ejecución.
3. El `i18n` de Angular en tiempo de build, con un solo idioma.

## Decisión

La opción 3. `LOCALE_ID` es `es-AR`; no hay archivos de traducción. Fechas, números y
tamaños se formatean con las funciones de `shared/util/format`. Los horarios se muestran en
la zona del jugador y en la de Argentina.

## Consecuencias

- **Bueno:** ningún texto queda escondido en el código; sin costo en ejecución.
- **Malo:** un atributo más por texto; los textos que manda la API están solo en español y
  habría que resolverlos aparte.

## Cómo se verifica

`@angular-eslint/template/i18n` como error. `ng extract-i18n` corre en la CI sin avisos.
