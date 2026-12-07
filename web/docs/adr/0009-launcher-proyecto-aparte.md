# 0009 · El launcher es un proyecto aparte; la web solo expone el manifiesto

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** D9 del plan

## En dos frases

Un launcher que descargue y actualice el cliente es otro proyecto, con otro ciclo de vida.
La web solo le ofrece `GET /api/client/manifest` y una tarjeta en Descargas, las dos detrás
de un flag.

## Contexto y problema

El `ClientLauncher` de OpenMU configura y abre el juego, pero no descarga ni actualiza. Hoy
el cliente completo se baja de MEGA.

## Opciones consideradas

1. Hacer el launcher dentro de este plan.
2. Proyecto aparte, con la web como proveedora del manifiesto.

## Decisión

La opción 2. El manifiesto (versión y lista de archivos con tamaño, SHA-256 y URL) está en
el contrato desde ahora. Con `features.launcher = false` responde 404.

## Consecuencias

- **Bueno:** la web no se demora por el launcher; el contrato ya está fijado para quien lo
  construya.
- **Malo:** hasta que exista, actualizar el juego es bajar un parche a mano.

## Cómo se verifica

Escenario `launcher` del mock. La prueba de contrato cubre el 200 y el 404. El patrón de
`ManifestFile.path` rechaza rutas absolutas y `..`.
