# 0028 · El Markdown se convierte y se sanea en el servidor

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

Las noticias y las páginas se escriben en Markdown en `web/content/`, y la API entrega HTML
ya convertido y saneado con una lista de etiquetas permitidas. El front lo muestra en un
único componente que lo vuelve a sanear, así que hay dos barreras y ningún conversor en el
bundle.

## Contexto y problema

Mostrar HTML es el lugar clásico del XSS. Convertir en el navegador suma una biblioteca al
bundle y complica Trusted Types.

## Opciones consideradas

1. Mandar Markdown y convertir en el front.
2. Convertir en el servidor y sanear en los dos lados.
3. Componer las páginas a mano en plantillas.

## Decisión

La opción 2. En el mock, `marked`; en el back, `commonmark-java` y OWASP Java HTML
Sanitizer. La lista de permitidos está en `04-contrato.md` §6. El front usa `mu-rich-text`,
el único lugar con `[innerHTML]`.

## Consecuencias

- **Bueno:** el contenido se edita sin tocar código; el mismo archivo alimenta al mock y al
  back; compatible con la CSP y Trusted Types.
- **Malo:** dos conversores que tienen que dar lo mismo; el contenido cambia con un
  despliegue o un volumen montado.

## Cómo se verifica

Pruebas con cargas de XSS conocidas en los dos conversores. En la Etapa B, la salida del
back se compara con las instantáneas del mock. ESLint prohíbe `innerHTML` fuera de
`mu-rich-text`.
