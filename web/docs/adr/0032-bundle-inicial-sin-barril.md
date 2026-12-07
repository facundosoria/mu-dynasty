# 0032 · Lo que llega al bundle inicial no importa el barril de `shared/ui`

- **Estado:** Aceptada
- **Fecha:** 2026-12-02
- **Origen:** Peso inicial de la Etapa A

## En dos frases

La cáscara, `widgets` iniciales y las pantallas de entrada importan `@shared/ui/<componente>`.
Un solo import del barril dejaba en el bundle inicial todo lo que usa cualquier pantalla,
incluido el overlay del CDK.

## Contexto y problema

La regla de límites pedía entrar a cada capa por su `index.ts`. Con las pantallas sumadas, el
inicial se acercó al límite de 170 KB por componentes que la portada no dibuja.

## Opciones consideradas

1. Subir el límite.
2. Partir el barril en varios.
3. Imports directos solo donde pesan, con `sideEffects: false` donde alcanza.

## Decisión

La opción 3. ESLint rechaza el barril en lo que llega al inicial y lo permite en las demás
pantallas perezosas. `data-access`, `dialog` y `toast` declaran que importarlos no hace nada, y
`widgets` puede ofrecer un `initial.ts` con lo que la cáscara necesita ya.

## Consecuencias

- **Bueno:** el inicial baja sin cambios visibles.
- **Malo:** dos formas de importar la misma capa, según quién importa.

## Cómo se verifica

`tools/initial-imports.spec.ts`, `tools/side-effects.spec.ts`, `npm run budgets` y Lighthouse.
