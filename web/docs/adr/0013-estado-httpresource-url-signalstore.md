# 0013 · Estado: `httpResource` primero, después la URL, y SignalStore solo donde hace falta

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

Los datos del servidor se leen con `httpResource`, lo que se puede compartir por enlace vive
en la URL, y solo el estado de interfaz complejo usa un SignalStore. Hay una regla de
decisión en vez de un store por pantalla.

## Contexto y problema

Casi todo el sitio es lectura. Un store global para datos que ya vienen cacheados por HTTP
sería ceremonia y otra copia del estado.

## Opciones consideradas

1. NgRx Store global.
2. Un SignalStore por feature.
3. Tres niveles: recurso, URL, store.

## Decisión

La opción 3. Stores de raíz solo para lo que comparten varias partes a la vez
(`LaunchStore`, `SiteStore`, `ServerStatusStore`); stores de feature para la wiki y la
búsqueda, provistos en la ruta. Los cuatro estados de una vista se resuelven una vez con
`toViewState` y `mu-async-view`.

## Consecuencias

- **Bueno:** los filtros del ranking y del catálogo son enlaces compartibles; menos código;
  una sola forma de mostrar cargando, vacío, error y sin conexión.
- **Malo:** hay que aplicar la regla con criterio; `@ngrx/signals` es una dependencia para
  pocos stores.

## Cómo se verifica

El validador busca `@if (x.isLoading())` suelto y lecturas directas de `ActivatedRoute`.
Pruebas unitarias de cada store y de los códecs de `queryParam`.
