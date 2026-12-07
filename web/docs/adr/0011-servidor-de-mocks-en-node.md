# 0011 · Servidor de mocks en Node con handlers de MSW, en lugar de un service worker

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (cambia el plan §6)

## En dos frases

Los datos simulados los sirve un proceso Node que monta los handlers de MSW en `/api`, no un
service worker en el navegador. Así el SSR también recibe datos y el sitio se puede revisar
desde un celular por la red local.

## Contexto y problema

El plan usaba MSW en el navegador. Pero el servidor de Angular también pide datos al
renderizar, y ahí no hay service worker; además, un service worker solo se registra con
HTTPS o en `localhost`, no en `http://192.168.x.x`.

## Opciones consideradas

1. MSW en el navegador y `msw/node` dentro del proceso del SSR.
2. Un servidor de mocks aparte, con los mismos handlers.
3. Un back falso escrito a mano.

## Decisión

La opción 2: `mocks/server.ts` en el puerto 4010. El escenario se elige por pedido con la
cookie `mu_scenario`.

## Consecuencias

- **Bueno:** un solo mecanismo para navegador, SSR y Playwright; escenarios en paralelo;
  pasar al back real es cambiar `MU_API_ORIGIN`.
- **Malo:** un proceso más en desarrollo; el SSR tiene que reenviar la cookie del escenario
  (un interceptor que solo existe en modo mock).

## Cómo se verifica

El e2e de humo corre contra `compose.mock.yaml`. `mocks/contract.spec.ts` recorre las 19
operaciones en los 12 escenarios. El build de producción no contiene `dev/`.
