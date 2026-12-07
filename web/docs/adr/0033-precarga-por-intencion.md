# 0033 · La cáscara y el hero precargan por intención, no por visibilidad

- **Estado:** Aceptada
- **Fecha:** 2026-12-02
- **Origen:** Presupuesto de JavaScript de la portada

## En dos frases

En un celular, los enlaces de la cáscara y «Pre-registrarme» precargan su pantalla al tocar,
enfocar o pasar por encima. Precargar por estar a la vista descargaba el registro entero en cada
visita a la portada.

## Contexto y problema

`HoverPreloadStrategy` precargaba en táctil todo enlace que entraba en pantalla. La cáscara
está siempre en pantalla, así que bajaba rutas que la mayoría no abre (unos 80 KB gzip).

## Opciones consideradas

1. Sacar la precarga.
2. Mantenerla y subir el presupuesto.
3. Precargar por intención lo que está siempre a la vista.

## Decisión

La opción 3. Los enlaces del contenido siguen precargando al verse.

## Consecuencias

- **Bueno:** la portada cumple su presupuesto de bytes.
- **Malo:** en táctil, la primera visita a esas pantallas espera su descarga.

## Cómo se verifica

las pruebas de la cáscara y del hero, y `resource-summary` de Lighthouse.
