# 0015 · Render por pedido en el servidor y prerender solo de la wiki; PWA diferida

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (cambia el plan §2 y §5.0a)

## En dos frases

Se prerenderiza solo lo que depende de datos versionados en el repo, la wiki; todo lo demás
se renderiza por pedido porque sale de la API y tiene que cambiar sin desplegar. El service
worker de la PWA se posterga: en esta etapa suma riesgo y no valor.

## Contexto y problema

El plan prerenderizaba todas las rutas públicas. Pero una página prerenderizada lleva en su
caché de transferencia los datos del día del build: descargas o rates
quedarían congelados.

## Opciones consideradas

1. Prerender de todo.
2. Render por pedido de todo.
3. Prerender de la wiki y render por pedido del resto.

## Decisión

La opción 3. `/_kit` se renderiza en el cliente. Las rutas que no existen responden 404 de
verdad. De la PWA quedan el manifiesto y los íconos; el modo sin conexión se evalúa después
de la Etapa B.

## Consecuencias

- **Bueno:** SEO en las 700 páginas de la wiki sin costo por pedido; el resto siempre está
  al día.
- **Malo:** hace falta un proceso Node en producción; el HTML no se puede cachear en una
  caché compartida por el nonce (ADR 0021); el build tarda más por el prerender.

## Cómo se verifica

`app.routes.server.ts` es la única lista de modos. Un e2e comprueba el 404 real y que
Descargas cambia cuando cambia el mock sin recompilar.
