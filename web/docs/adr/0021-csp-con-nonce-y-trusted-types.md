# 0021 · CSP estricta con nonce por pedido y Trusted Types

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Plan §3.5 (define el mecanismo)

## En dos frases

Cada respuesta HTML lleva una CSP sin `unsafe-inline` ni `unsafe-eval`, con un nonce nuevo
por pedido, y Trusted Types bloquea la escritura de HTML sin sanear. Angular renderiza con
un nonce marcador y el servidor Node lo reemplaza al responder, lo que sirve igual para las
páginas renderizadas por pedido y para las prerenderizadas.

## Contexto y problema

`autoCsp` de Angular no cubre el SSR, y una página prerenderizada no puede traer un nonce
por pedido. Hacían falta nonces sin renunciar al prerender de la wiki.

## Opciones consideradas

1. CSP por hashes.
2. Nonce real solo en las rutas renderizadas por pedido.
3. Nonce marcador, aleatorio por build, que `server.ts` reemplaza en todo HTML.

## Decisión

La opción 3. El marcador se guarda en `dist/server`, nunca se sirve, y solo se reemplaza en
HTML producido por el propio render. Turnstile se permite únicamente en `/registro`.

## Consecuencias

- **Bueno:** un solo camino para todo el HTML; XSS almacenado o reflejado no ejecuta
  scripts.
- **Malo:** el HTML no se cachea en cachés compartidas; hay que mantener el reemplazo.

## Cómo se verifica

Un e2e recorre todas las rutas escuchando `securitypolicyviolation`: cero violaciones. Dos
pedidos devuelven nonces distintos y el marcador no aparece en ninguna respuesta. Si W1c no
logra el reemplazo sobre el prerender, la wiki pasa a render por pedido y se anota acá.
