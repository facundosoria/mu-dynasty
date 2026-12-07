# 0023 · Sin sesión en la primera versión: CSRF con Fetch Metadata y verificación de `Origin`

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (precisa el plan §3.5)

## En dos frases

La primera versión no tiene login, sesión ni cookies propias, así que no hay credenciales
que un sitio ajeno pueda usar en nombre del usuario. La única escritura, el registro, se
protege rechazando pedidos de otro origen con Fetch Metadata y `Origin`, además de Turnstile.

## Contexto y problema

El plan pedía el CSRF por cookie de Spring Security. Ese mecanismo protege una sesión; sin
sesión agrega una cookie y un pedido extra sin cubrir ningún ataque.

## Opciones consideradas

1. Token CSRF por cookie desde ahora.
2. Ninguna defensa, porque no hay sesión.
3. Política de aislamiento por Fetch Metadata, `Origin` permitido y solo JSON.

## Decisión

La opción 3: un filtro rechaza en `/api` los pedidos con `Sec-Fetch-Site` distinto de
`same-origin` (o `none` en navegación), exige `Origin` del sitio en los métodos no seguros y
solo acepta `application/json`. CORS cerrado. Cuando llegue el panel de cuenta (Fase 9) se
suman la sesión con cookie `__Host-` y el token CSRF de Spring Security.

## Consecuencias

- **Bueno:** sin estado ni cookies (sin banner); el back escala sin sesión compartida.
- **Malo:** hay que rehacer esta parte al agregar login, y está previsto.

## Cómo se verifica

Pruebas del filtro: `cross-site`, `Origin` ajeno y `text/plain` reciben 403 o 415. ZAP
*baseline*. Ninguna respuesta lleva `Set-Cookie`.
