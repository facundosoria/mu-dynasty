# 0019 · `JdbcClient` sobre vistas de solo lectura; sin JPA y sin escribir en ninguna base

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (cambia el plan §2: sin esquema propio con tablas)

## En dos frases

El back lee el ranking con SQL explícito sobre vistas `web.ranking_*`, con un rol que solo
puede hacer `SELECT` sobre ellas, y no escribe en ninguna base. Si la web se compromete, no
hay nada que pueda modificar en el juego.

## Contexto y problema

Los niveles no son columnas: están en `data."StatAttribute"`, una fila por estadística. No
hay entidades con ciclo de vida, solo consultas. Las noticias salen de Markdown y la
configuración de archivos, así que la web no necesita tablas propias.

## Opciones consideradas

1. JPA con entidades sobre las tablas de OpenMU.
2. `JdbcClient` sobre las tablas de OpenMU.
3. `JdbcClient` sobre vistas propias, con rol dedicado.

## Decisión

La opción 3. Las vistas se crean con scripts versionados que corre aparte un rol dueño del
esquema `web`; la aplicación arranca con `web_readonly`. Idempotencia y límite de pedidos
viven en memoria.

## Consecuencias

- **Bueno:** las vistas son el contrato con el modelo de OpenMU y aíslan sus cambios; sin
  cuenta, email ni IP expuestos; arranque más liviano.
- **Malo:** un cambio del esquema de OpenMU rompe las vistas (lo detecta la CI); con más de
  una instancia, idempotencia y límites necesitarían un almacén compartido.

## Cómo se verifica

Testcontainers con el esquema real: las consultas devuelven lo esperado y un `INSERT` con
`web_readonly` falla. ArchUnit: nadie importa `jakarta.persistence`.
