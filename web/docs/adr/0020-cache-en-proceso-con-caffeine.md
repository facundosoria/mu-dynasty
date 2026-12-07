# 0020 · Caché en proceso con Caffeine y último valor bueno ante fallas

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

Las respuestas del juego y del ranking se guardan en memoria con Caffeine, con un tiempo de
vida por dato. Si la fuente falla, se sirve el último valor bueno marcado con su hora, así
el sitio sigue de pie aunque OpenMU esté caído.

## Contexto y problema

La portada no puede pegarle al juego en cada visita, y una caída de OpenMU no tiene que
tirar la web.

## Opciones consideradas

1. Sin caché.
2. Redis.
3. Caffeine en el proceso.

## Decisión

La opción 3: hay una sola instancia y los datos se recalculan en milisegundos. Tiempos:
estado 15 s, eventos 60 s, ajustes 60 s, ranking 5 min. El adaptador de caché envuelve al
puerto de salida; el dominio no sabe que existe. Los `Cache-Control` de `04-contrato.md` §5
se suman para el navegador.

## Consecuencias

- **Bueno:** sin infraestructura nueva; carga acotada sobre OpenMU y la base; `updatedAt`
  dice qué tan viejo es el dato.
- **Malo:** la caché se pierde al reiniciar; no escala a varias instancias sin cambiarla
  (detrás del mismo puerto).

## Cómo se verifica

Pruebas con WireMock: N pedidos dentro del tiempo de vida producen una sola llamada; con la
fuente caída se devuelve el último valor. Métricas de aciertos en Micrometer.
