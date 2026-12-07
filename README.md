> **Proyecto personal y sin fines comerciales.** Lo hicimos para aprender, para jugar y para aprender a gestionar y
> mantener servidores de un juego. Está basado en [OpenMU](https://github.com/MUnique/OpenMU) (licencia MIT) y en
> MuMain (cliente de código abierto de terceros). **No tiene ninguna afiliación con Webzen.** En este repositorio **no se
> distribuyen el cliente del juego ni sus recursos** (modelos, texturas, mapas, música, logos, iconos de items).
> **Estado: en desarrollo.**

<!-- PORTADA: logo de la web de MU Dynasty, hecho por nosotros (web/frontend/src/app/shared/ui/logo) -->
<p align="center"><img src="docs/media/portada-logo.png" alt="MU Dynasty · Reforge" width="420"></p>

# MU Dynasty

Servidor de MU Online Season 6 sobre OpenMU, hecho entre varios compañeros. Corre **solo en local** (Docker Compose): no hay
ningún servidor en línea. Este repositorio es una **vitrina**: reúne lo que escribimos nosotros, con sus pruebas y su
documentación, y deja afuera todo lo que no es nuestro o no se puede redistribuir. Por eso **no es un proyecto que se
compile entero desde acá** (ver [Qué hay y qué no](#qué-hay-y-qué-no)).

![Arquitectura](docs/media/01-arquitectura.png)

## Stack

| Tecnología | Dónde aparece |
|---|---|
| .NET 10 / C# | `OpenMU/src/MuControl` (`net10.0`), `Launcher/` |
| PostgreSQL 19 | compose del servidor (`image: postgres:19`) |
| Entity Framework Core | persistencia del servidor (de OpenMU) y *update plug-ins* propios |
| Blazor (panel de OpenMU) | integrado con el puente de gestión que usa MuControl |
| Docker Compose / nginx | despliegue local del servidor |
| OpenTelemetry + Grafana LGTM | opcional, de OpenMU |
| WPF + Velopack + BouncyCastle (Ed25519) + NUnit | `Launcher/` |
| Angular 22 (SSR), Vitest, Playwright, Stryker, Lighthouse CI | `web/frontend/package.json` |
| OpenAPI 3.1, Orval, MSW | `web/api/openapi.yaml`, `web/README.md` |
| PowerShell | `scripts/management`, scripts de build y publicación |

## Lo que es nuestro

### MuControl: consola de operaciones
`OpenMU/src/MuControl` + `scripts/management` + [`docs/openmu-control-plane.md`](docs/openmu-control-plane.md).
UI web, API JSON, diario de auditoría, eventos, plugins y CLI en PowerShell para operar el servidor sin tocar la base.
No monta el socket de Docker, no ejecuta comandos de GM y usa un token interno distinto del del operador. Toda
mutación pasa antes por un *dry-run*.

![MuControl](docs/media/05-mucontrol.gif)

### Launcher con manifiestos firmados
`Launcher/` (WPF, .NET 10). El manifiesto del cliente necesita **dos firmas Ed25519** con claves separadas y los
archivos se escriben después de verificar su hash. Descarga por paquetes con reanudación, aplicación con diario
(`apply.journal`: si se corta, revierte o completa), verificación de integridad y un publicador (`mud-publish`).
Tiene 16 ADR en `Launcher/docs/adr` y un modo `--demo` que genera las capturas sin servidor (los datos de las capturas,
como la cantidad de jugadores, son de demostración).

![Launcher](docs/media/04-launcher.gif)

### Balance como problema de datos
El balance de clases se trata como una medición con tests, no como una opinión: `OpenMU/tests/…/Balance/` llama a
`AttackableExtensions.CalculateDamageAsync` (la misma función que usa el servidor) contra un monstruo real, con
**20.000 ataques por combinación** a nivel 400, 15 resets (`docs/pve-balance/05-mediciones-offline.md`). El contrato es
que una skill de referencia mate al monstruo de prueba en **30 s ± 10 %**; los tiempos con buffs de party están en
`docs/pve-balance/10-tiempos-con-buffs.md`. En el gráfico, de las 44 filas de las builds de referencia, 35 caen dentro de
la banda; las que no, son High Elf (Triple Shot −24,9 %, Multi-Shot −50,6 %) y Lord Emperor, que todavía **no está
ajustado**. Lo dejamos a la vista a propósito.

![Medidor de balance](docs/media/03-balance-medidor.png)

### Portal web con cobertura
`web/`: Angular 22 con render en el servidor, CSP estricta con nonce, contrato OpenAPI escrito a mano del que salen el
cliente y los mocks, y 34 ADR. Hoy es el **front completo contra un servidor de mocks** (el back está diseñado en los
ADR pero no escrito). Cobertura medida con `ng test --coverage` sobre este mismo código: **98,8 % de líneas
(4.215/4.265) y 94,3 % de ramas (3.713/3.937)**, con 1.439 tests unitarios en 185 archivos.

![Portal](docs/media/08-portal.gif)

### Update plug-ins
28 *update plug-ins* propios (más un helper) en `OpenMU/src/Persistence/Initialization/Updates/` (de 291 que hay en
total): rebalanceo de High Elf, Blade Master y Grand Master, tablas de *rise* de armas, cooldowns, escalado por
agilidad, mapa de pruebas, desactivar Gens, etc. Con sus tests en `OpenMU/tests/MUnique.OpenMU.Persistence.Initialization.Tests`.

### Sincronización con upstream
`docs/upstream-sync/` cuenta cómo actualizamos a una versión nueva de OpenMU sin perder la base (probado sobre una
copia).

## Cifras, con su fuente

| Qué | Valor | Cómo se obtuvo |
|---|---|---|
| Tests del servidor | **6.649** (6.630 superados, 19 omitidos a propósito) | `dotnet test -c Release` de los 4 proyectos, el 2026-12-06 |
| Cobertura del portal | 98,8 % líneas / 94,3 % ramas | `ng test --no-watch --coverage` en este repositorio |
| Skills medidas | 20.000 ataques por combinación | `docs/pve-balance/05-mediciones-offline.md` |
| Contrato de tiempo para matar | 30 s ± 10 % | `docs/pve-balance/HANDOFF.md`, `10-tiempos-con-buffs.md` |

![Tests](docs/media/02-tests.png)

Un test (`SkillAttributeInitializationRaceTests`) falló una vez durante la corrida completa, por una carrera bajo
carga, y pasó al volver a correrlo solo; lo mostramos tal cual en la captura. **No hay mediciones propias de rendimiento
del servidor** (latencia, jugadores simultáneos): la única línea base de arranque es el proyecto `Measurements` de
OpenMU, que no es nuestro.

## Capturas

| | |
|---|---|
| Login (secuencia) | ![](docs/media/09-login-secuencia.png) |
| Portal | ![](docs/media/08-portal-home.png) |

### Dentro del cliente original

![Selección de servidor](docs/media/10-cliente-seleccion-servidor.png)

*Capturas del cliente original de MU Online, © Webzen. Sin afiliación.*

## Qué hay y qué no

Hay: `OpenMU/src/MuControl`, `scripts/management`, los 28 update plug-ins propios y sus tests, el medidor de balance
(`OpenMU/tests/…/Balance/`) y `docs/pve-balance/`, `Launcher/` (sin `publish/`), `docs/upstream-sync/` y `web/` (sin la
página de donaciones). `OpenMU/LICENSE` conserva el aviso original de MIT.

No hay: el cliente (`MuMain/` y `Client/`), logos ni iconos de items del juego, la wiki de items, el tablero interno ni
ninguna clave. El portal web lee un archivo de datos generado por la wiki (`docs/wiki/data/wiki-data.json`) que no se
incluye, así que su sección de wiki necesita ese archivo para correr y una prueba que lo compara con la wiki
(`legacy-in-sync.spec.ts`) se quitó.

## Créditos

- [OpenMU](https://github.com/MUnique/OpenMU) © 2017 MUnique, licencia MIT: el servidor sobre el que trabajamos.
- MuMain (cliente de código abierto de terceros): el cliente en el que se basa el nuestro (no se distribuye acá).
- Fuentes del launcher (Cormorant Unicase, Josefin Sans): SIL OFL, con sus textos en `Launcher/`.

Ver también [`NOTICE.md`](NOTICE.md).
