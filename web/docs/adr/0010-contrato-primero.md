# 0010 · Contrato primero: OpenAPI 3.1 escrito a mano, cliente generado y prueba de contrato

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (corrige el plan §3.4b)

## En dos frases

La API se define en `web/api/openapi.yaml`, escrito a mano, y de ahí Orval genera el cliente
de Angular, los esquemas de validación y los mocks. El back implementa ese archivo y una
prueba compara lo que publica con el contrato, así que front y back no pueden
desincronizarse.

## Contexto y problema

El front se construye primero, sin back. El plan decía a la vez «contrato primero» y «el
contrato sale de los controladores»: no pueden ser ciertas las dos.

## Opciones consideradas

1. Código primero: springdoc genera el OpenAPI desde los controladores.
2. Contrato primero con interfaces de Spring generadas.
3. Contrato primero, controladores y `record` a mano, y prueba de contrato con `oasdiff`.

## Decisión

La opción 3. La 1 exige tener el back antes que el front. La 2 depende de plantillas de
generación que producen clases, no `record`.

## Consecuencias

- **Bueno:** una sola fuente; los modelos del front nunca se escriben a mano; las
  validaciones del formulario salen del contrato.
- **Malo:** el YAML se mantiene a mano; un cambio de contrato afecta a todas las unidades y
  se integra primero.

## Cómo se verifica

Spectral en cada PR; `mocks/contract.spec.ts` valida cada handler contra los esquemas;
`ContractTest` del back falla ante cualquier diferencia de rutas, esquemas o estados. W1
fija la versión de Orval y los nombres de sus opciones.
