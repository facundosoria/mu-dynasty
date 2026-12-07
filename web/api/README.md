# Contrato de la API

`openapi.yaml` (OpenAPI 3.1) está escrito a mano y es la fuente de verdad del front, del
servidor de mocks de la Etapa A y del back de la Etapa B
([ADR 0010](../docs/adr/0010-contrato-primero.md)). Las convenciones, la paginación, los errores
y la caché están en [04-contrato.md](../docs/architecture/04-contrato.md).

## Cómo se cambia

1. Editar `openapi.yaml` y, si hace falta, sus ejemplos.
2. `npm run api:lint` (Spectral) tiene que terminar sin errores.
3. `npm run api:generate` regenera cliente, esquemas y mocks. Lo generado no se versiona.
4. `mocks/contract.spec.ts` valida que cada handler respete el contrato nuevo.
5. En la Etapa B, la prueba de contrato del back compara el OpenAPI de springdoc con este
   archivo usando `oasdiff`: cualquier diferencia en rutas, parámetros, esquemas o códigos de
   estado rompe el build.
6. En cada PR, `oasdiff breaking` contra la rama de integración marca los cambios
   incompatibles. Uno incompatible exige un ADR y, después de la apertura, una ruta `/api/v2`.

Los comandos se corren desde `web/frontend/`.

## Reglas de lint

`.spectral.yaml` extiende `spectral:oas` y agrega ocho reglas propias, todas con severidad
`error`: `mu-operation-id-camel`, `mu-paths-kebab`, `mu-properties-camel`,
`mu-response-example`, `mu-problem-json`, `mu-no-inline-enum-dup`, `mu-required-nullable` y
`mu-cache-header`. Las dos que necesitan lógica propia están en `functions/`.
