# 0018 · Back como monolito modular (Spring Modulith) con hexágono por módulo

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** Plan §3.3

## En dos frases

El back es una sola aplicación dividida en módulos con límites que un test verifica, y cada
módulo separa dominio, casos de uso y adaptadores. Da el orden de los microservicios sin su
costo de operación.

## Contexto y problema

Es una API chica, de un solo equipo y un solo despliegue. Aun así integra dos sistemas
ajenos (la API de OpenMU y su base) que no tienen que filtrarse a todo el código.

## Opciones consideradas

1. Capas clásicas (`controller`, `service`, `repository`) para toda la aplicación.
2. Microservicios.
3. Monolito modular con hexágono por módulo.

## Decisión

La opción 3. Módulos: `shared`, `site`, `serverstatus`, `ranking`, `events`, `content`,
`accounts` y `gameserver`. `gameserver` es el único que conoce la API de OpenMU; los demás
ven puertos propios. Java 25, Spring MVC con hilos virtuales.

## Consecuencias

- **Bueno:** un módulo se entiende solo; el dominio se prueba sin Spring; cambiar la fuente
  de un dato es cambiar un adaptador.
- **Malo:** más paquetes e interfaces que en capas clásicas; en módulos de pura lectura el
  dominio es fino.

## Cómo se verifica

`ApplicationModules.verify()` y las reglas de ArchUnit de `03-backend.md` corren en cada
build. Modulith genera el diagrama de módulos para `docs/architecture/`.
