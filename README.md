<!-- PORTADA: logo de la web de MU Dynasty, logo de la web del proyecto (web/frontend/src/app/shared/ui/logo) -->
<p align="center"><img src="docs/media/portada-logo.png" alt="MU Dynasty · Reforge" width="420"></p>

<p align="center">
  <img src="docs/media/00-portada-personajes.jpg" alt="Selección de personaje en mi servidor local: Blade Master, Grand Master, High Elf, Lord Emperor y Doble Maestro de nivel 400, de una cuenta de prueba" width="100%">
</p>
<p align="center"><sub>Selección de personaje en mi servidor local, con una cuenta de prueba. Captura del cliente original, © Webzen. Sin afiliación.</sub></p>

# MU Dynasty

Servidor de MU Online Season 6 sobre OpenMU. Corre **solo en local** (Docker Compose): no hay ningún servidor en línea.

> **Proyecto personal y sin fines comerciales.** Lo hago para aprender, para jugar y para aprender a gestionar y
> mantener servidores de un juego. Está basado en [OpenMU](https://github.com/MUnique/OpenMU) (licencia MIT) y en
> MuMain (cliente de código abierto de terceros). **No tiene ninguna afiliación con Webzen.** En este repositorio **no se
> distribuyen el cliente del juego ni sus recursos** (modelos, texturas, mapas, música, logos, iconos de items).
> **Estado: en desarrollo.**

## Por qué existe

Es un proyecto mío. Me gustan los videojuegos y elegí MU Online porque me recordaba a mi infancia: quería levantar mi
propio servidor y administrarlo. Es un juego con muchos problemas de seguridad, y eso me llevó a investigar. Así encontré
dos proyectos de código abierto, OpenMU para el servidor y MuMain para el cliente, y a partir de ahí empezó todo.

Yo me encargo de la infraestructura y del servidor. Algunos compañeros se sumaron a colaborar en partes del proyecto.

Este repositorio es una **vitrina**: reúne lo propio del proyecto, con sus pruebas y su documentación, y deja afuera todo
lo que es de terceros o no se puede redistribuir. Por eso **no es un proyecto que se
compile entero desde acá** (ver [Qué hay y qué no](#qué-hay-y-qué-no)).

## En el juego

El cliente conectado a mi servidor local, con la interfaz clásica y una cuenta de prueba.

![En el juego](docs/media/14-en-juego.gif)

| Login | En Noria |
|---|---|
| ![Pantalla de login](docs/media/11-login.png) | ![Personaje en Noria](docs/media/13-en-juego-noria.png) |

*Capturas del cliente original de MU Online, © Webzen. Sin afiliación.*

## Arquitectura

![Arquitectura](docs/media/01-arquitectura.png)

## Stack

| Tecnología | Dónde aparece |
|---|---|
| .NET 10 / C# | `OpenMU/src/MuControl` (`net10.0`), `Launcher/` |
| PostgreSQL 19 | compose del servidor (`image: postgres:19`; el compose no está en esta vitrina) |
| Entity Framework Core | persistencia del servidor (de OpenMU) y *update plug-ins* propios |
| Blazor (panel de OpenMU) | integrado con el puente de gestión que usa MuControl |
| Docker Compose / nginx | despliegue local del servidor |
| OpenTelemetry + Grafana LGTM | opcional, de OpenMU |
| WPF + Velopack + BouncyCastle (Ed25519) + NUnit | `Launcher/` |
| Angular 22 (SSR), Vitest, Playwright, Stryker, Lighthouse CI | `web/frontend/package.json` |
| OpenAPI 3.1, Orval, MSW | `web/api/openapi.yaml`, `web/README.md` |
| PowerShell | `scripts/management`, scripts de build y publicación |

## Infraestructura

Es la parte que hago yo: levantar el servidor, mantenerlo y operarlo.

- **Todo en Docker Compose:** la base PostgreSQL, el servidor de OpenMU (ConnectServer y GameServers), el panel, MuControl
  y nginx como puerta de entrada. Los puertos del juego quedan publicados para el cliente; la base y los paneles de
  gestión escuchan solo en `127.0.0.1`.
- **Operación sin tocar la base:** el día a día se hace desde MuControl (web, API y CLI en PowerShell), con dry-run,
  motivo obligatorio y diario de auditoría en un volumen propio.
- **Actualizar sin perder datos:** para pasar a una versión nueva de OpenMU hice un backup, copié el volumen de la base a
  un entorno de prueba aparte, levanté el servidor nuevo sobre la copia y lo probé jugando antes de tocar nada real
  (`docs/upstream-sync/`).
- **Observabilidad:** OpenTelemetry con Grafana LGTM, opcional, que trae OpenMU.
- **Distribución del cliente:** el launcher descarga y actualiza el cliente por paquetes desde manifiestos firmados, y
  `mud-publish` arma y publica esos manifiestos.

## Seguridad

MU Online es un juego con muchos agujeros conocidos, y por eso arrancó el proyecto. Lo que hay hoy:

- **Launcher:** el manifiesto del cliente necesita dos firmas Ed25519 con claves separadas, cada archivo se escribe recién
  después de verificar su hash y las reglas de integridad también van firmadas. Las decisiones y los riesgos que quedan
  aceptados están escritos como ADR en `Launcher/docs/adr` (por ejemplo, la carga de DLL desde la carpeta de
  instalación), con pruebas de ataque que los verifican.
- **MuControl:** no monta el socket de Docker ni ejecuta comandos de GM; habla con el servidor por un puente interno con
  su propio token, distinto del del operador. La sesión web solo se acepta desde loopback y mismo origen. Los logs y la
  auditoría ocultan contraseñas, tokens y claves.
- **Portal web:** CSP estricta con nonce por pedido y Trusted Types, protección contra CSRF con Fetch Metadata y
  `Origin`, y contraseñas según NIST con rechazo de las filtradas (Have I Been Pwned por k-anonimato). Cada decisión
  tiene su ADR en `web/docs/adr`.
- **Sin secretos en el repo:** las claves se generan en archivos locales ignorados por git.

## Lo propio del proyecto

### MuControl: consola de operaciones
`OpenMU/src/MuControl` + `scripts/management` + [`docs/openmu-control-plane.md`](docs/openmu-control-plane.md).
UI web, API JSON, diario de auditoría, eventos, plugins y CLI en PowerShell para operar el servidor sin tocar la base.
No monta el socket de Docker, no ejecuta comandos de GM y usa un token interno distinto del del operador. Toda
mutación pasa antes por un *dry-run*.

![MuControl](docs/media/05-mucontrol.gif)

**Mapa en vivo.** Muestra cada mapa del servidor en tiempo real: jugadores, mobs, mobs de invasión y NPCs, con filtros
por tipo, el detalle de lo que se selecciona (clase, nivel, posición, vida) y la lista de jugadores del mapa. Desde ahí se
puede teletransportar a un jugador o sacar mobs. Está hecho sobre la API REST de MuControl, porque el mapa
viejo de OpenMU dependía del circuito de Blazor y de three.js por CDN, que la política de seguridad no permite.

![Mapa en vivo](docs/media/05-mucontrol-mapa-en-vivo.png)

### Launcher con manifiestos firmados
`Launcher/` (WPF, .NET 10). El manifiesto del cliente necesita **dos firmas Ed25519** con claves separadas y los
archivos se escriben después de verificar su hash. Descarga por paquetes con reanudación, aplicación con diario
(`apply.journal`: si se corta, revierte o completa), verificación de integridad y un publicador (`mud-publish`).
Tiene sus decisiones de diseño documentadas como ADR en `Launcher/docs/adr` y un modo `--demo` que genera las capturas sin servidor (los datos de las capturas son de demostración).

![Launcher](docs/media/04-launcher.gif)

### Balance como problema de datos
El balance de clases se trata como una medición con tests, no como una opinión: `OpenMU/tests/…/Balance/` llama a
`AttackableExtensions.CalculateDamageAsync` (la misma función que usa el servidor) contra un monstruo real, con
**20.000 ataques por combinación** a nivel 400, 15 resets (`docs/pve-balance/05-mediciones-offline.md`). El contrato es
que una skill de referencia mate al monstruo de prueba en **30 s ± 10 %**; los tiempos con buffs de party están en
`docs/pve-balance/10-tiempos-con-buffs.md`. En el gráfico se ve qué builds de referencia caen dentro de
la banda; las que no, son High Elf (Triple Shot −24,9 %, Multi-Shot −50,6 %) y Lord Emperor, que todavía **no está
ajustado**. Lo dejo a la vista a propósito.

![Medidor de balance](docs/media/03-balance-medidor.png)

#### Cómo se midió

| Qué | Cómo |
|---|---|
| Skills medidas | 20.000 ataques por combinación (`docs/pve-balance/05-mediciones-offline.md`) |
| Contrato de tiempo para matar | 30 s ± 10 % (`docs/pve-balance/HANDOFF.md`, `10-tiempos-con-buffs.md`) |

**No hay mediciones propias de rendimiento del servidor** (latencia, carga de jugadores): la única línea base de arranque
es el proyecto `Measurements` de OpenMU, que no es mío.

### Portal web
`web/`: Angular 22 con render en el servidor, CSP estricta con nonce, contrato OpenAPI escrito a mano del que salen el
cliente y los mocks, y sus decisiones documentadas como ADR. Hoy es el **front completo contra un servidor de mocks** (el back está diseñado en los
ADR pero no escrito). Tiene tests unitarios con cobertura medida (`ng test --coverage`) sobre este mismo código.

![Portal](docs/media/08-portal.gif)

### Update plug-ins
*Update plug-ins* propios en `OpenMU/src/Persistence/Initialization/Updates/`, aparte de los que trae OpenMU: rebalanceo de High Elf, Blade Master y Grand Master, tablas de *rise* de armas, cooldowns, escalado por
agilidad, mapa de pruebas, desactivar Gens, etc. Con sus tests en `OpenMU/tests/MUnique.OpenMU.Persistence.Initialization.Tests`.

### Sincronización con upstream
`docs/upstream-sync/` cuenta cómo actualicé el servidor a una versión nueva de OpenMU sin perder la base (probado sobre una
copia).

## Más capturas del portal

| | |
|---|---|
| Login (secuencia) | ![](docs/media/09-login-secuencia.png) |
| Portal | ![](docs/media/08-portal-home.png) |

## Cómo correrlo

El servidor completo no se levanta desde este repositorio: faltan OpenMU, el compose del servidor y el cliente. Lo que sí
se puede correr solo es el launcher en modo demo, con datos de mentira y sin servidor (Windows y SDK de .NET 10):

```sh
dotnet run --project Launcher/src/MuDynasty.Launcher.App -c Release -- --demo
```

El portal web tiene sus instrucciones en [`web/README.md`](web/README.md), pero necesita el archivo de datos de la wiki
que no se publica (ver abajo).

## Qué hay y qué no

Hay: `OpenMU/src/MuControl`, `scripts/management`, los update plug-ins propios y sus tests, el medidor de balance
(`OpenMU/tests/…/Balance/`) y `docs/pve-balance/`, `Launcher/` (sin `publish/`), `docs/upstream-sync/` y `web/` (sin la
página de donaciones). `OpenMU/LICENSE` conserva el aviso original de MIT.

No hay: el cliente (`MuMain/` y `Client/`), logos ni iconos de items del juego, la wiki de items, el tablero interno ni
ninguna clave. El portal web lee un archivo de datos generado por la wiki (`docs/wiki/data/wiki-data.json`) que no se
incluye: sin él no corren los scripts de arranque ni las imágenes de Docker del portal. También se quitó la prueba que lo compara con la wiki
(`legacy-in-sync.spec.ts`).

## Créditos

- [OpenMU](https://github.com/MUnique/OpenMU) © 2017 MUnique, licencia MIT: el servidor sobre el que trabajo.
- MuMain (cliente de código abierto de terceros): el cliente en el que se basa el del proyecto (no se distribuye acá).
- Fuentes del launcher (Cormorant Unicase, Josefin Sans): SIL OFL, con sus textos en `Launcher/`.

Ver también [`NOTICE.md`](NOTICE.md).
