# 0026 · Estrategia de pruebas: pirámide, mutación en el dominio y umbrales que rompen la CI

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Plan §3.4b y §7

## En dos frases

Muchas pruebas unitarias del dominio, bastantes de componentes y pocas de punta a punta, con
pruebas de mutación que confirman que las del dominio detectan errores de verdad. Cobertura,
duplicación, accesibilidad y rendimiento tienen un número, y la CI falla si no se cumple.

## Contexto y problema

La cobertura sola no dice si una prueba sirve. Y un criterio de calidad que solo informa se
deja de mirar.

## Opciones consideradas

1. Sobre todo e2e.
2. Solo unitarias con un mínimo de cobertura.
3. Pirámide con mutación en el dominio y umbrales bloqueantes.

## Decisión

La opción 3. Cobertura ≥ 80 % en código nuevo y ≥ 90 % en dominio; mutación ≥ 70 % (Stryker
y PIT); duplicación ≤ 2 % (jscpd y CPD); axe en cero; Lighthouse ≥ 95. El detalle está en
`07-calidad-y-pruebas.md`.

## Consecuencias

- **Bueno:** la wiki no puede calcular distinto sin que algo falle; los límites de
  arquitectura también son pruebas.
- **Malo:** la mutación tarda y corre de noche; las capturas de referencia hay que
  mantenerlas.

## Cómo se verifica

`web-ci.yml` y el quality gate de Sonar. El validador comprueba que cada criterio de
aceptación del brief tenga su prueba.
