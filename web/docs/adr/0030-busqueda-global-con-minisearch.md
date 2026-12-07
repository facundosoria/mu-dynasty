# 0030 · Búsqueda global con un índice de MiniSearch armado en el build

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Plan, Fase 6

## En dos frases

La paleta de `Ctrl+K` busca items, sets, noticias y páginas en un índice que se arma en el
build y se descarga recién cuando se abre la búsqueda. No hace falta un servicio de
búsqueda, y tolera errores de tipeo y tildes.

## Contexto y problema

Son unos 800 documentos que cambian con cada despliegue. Un motor en el servidor sería
infraestructura para un problema que entra en un archivo.

## Opciones consideradas

1. Búsqueda en el back.
2. Un servicio externo.
3. Índice estático con MiniSearch en el cliente.

## Decisión

La opción 3. `scripts/build-search-index.ts` arma el índice desde `wiki-data.json`,
`web/content/` y la lista de rutas. La feature `search` se carga con `import()` dinámico; el
encabezado solo conoce el token `SEARCH_LAUNCHER`.

## Consecuencias

- **Bueno:** respuesta instantánea y sin red; nada de búsqueda en el bundle inicial.
- **Malo:** las noticias nuevas aparecen en la búsqueda recién en el siguiente build; el
  índice pesa (se mide, con un tope de 150 KB comprimido).

## Cómo se verifica

Pruebas del armado del índice y de la relevancia con consultas con errores («dragn armor»,
«angel» sin tilde). e2e de teclado y axe sobre la paleta. `minisearch` no aparece en el
trozo inicial.
