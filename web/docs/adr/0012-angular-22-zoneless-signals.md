# 0012 · Angular 22 sin zone.js, standalone, signals y Signal Forms

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura

## En dos frases

El front usa Angular 22 en su forma actual: sin zone.js, componentes standalone, signals
para todo el estado y Signal Forms para el formulario. Es menos JavaScript, reactividad
fina y el Angular que se pide hoy en una entrevista.

## Contexto y problema

El plan dejaba Signal Forms condicionado a que fuera estable. En Angular 22 lo es, y OnPush
pasa a ser el valor por defecto.

## Opciones consideradas

1. Angular 22 con Signal Forms.
2. Angular 22 con Reactive Forms tipados.
3. La versión mayor más nueva que exista al arrancar.

## Decisión

La opción 1. W1 instala la última 22.x estable y la fija sin `^`. Si ya salió una versión
mayor siguiente, no se usa: una versión recién publicada no es base para una pieza de
portfolio.

## Consecuencias

- **Bueno:** sin `subscribe` en componentes; el formulario valida con el esquema del
  contrato; SSR e hidratación incremental de fábrica.
- **Malo:** las bibliotecas de terceros que dependen de zone.js quedan afuera; hay menos
  material escrito sobre Signal Forms.

## Cómo se verifica

`zone.js` no está en `package.json`. ESLint exige `prefer-signals` y `prefer-inject`. W4f
confirma el nombre de `validateStandardSchema` en la versión instalada.

## Versión instalada

Angular 22.3.0 (`@angular/*`, CLI y build), fijada sin `^` por la unidad W1.
