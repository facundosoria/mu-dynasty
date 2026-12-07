# Informe: qué cambió en los repos originales desde que nos basamos en ellos

Fecha: 2026-11-25. Comparación hecha contra `origin/dev` (`36c8ad28`).

## 1. ¿De verdad nos basamos en esos commits?

Sí. El primer commit del repo (`182d9851`, "Import OpenMU and MuMain local project",
2026-07-24) es una copia de dos commits concretos de upstream más un poco de trabajo
local que ya existía antes del import. El historial de upstream no está en nuestro
repo (se importaron como archivos), así que la verificación se hizo comparando el
contenido árbol contra árbol con cada commit de upstream de esas semanas.

### OpenMU — `MUnique/OpenMU`

Base: **`4e806cbe6`** (2026-07-22, merge del PR #840 "fix-admin-panel-account-search").

| Commit de upstream | Archivos distintos a nuestro import |
|---|---|
| `f95498770` (#834, 21/07) | 33 |
| `2e117c267` (#839, 22/07) | 27 |
| `88535b63a` (#841, 22/07) | 6 |
| **`4e806cbe6` (#840, 22/07)** | **2** |
| `294ac1c7e` (#842, 23/07) | 7 |
| `8b52cead9` (#831, 23/07) | 22 |

Los únicos 2 archivos distintos son cambios locales nuestros:
`deploy/all-in-one/docker-compose.override.yml` (modificado) y
`src/Startup/Properties/launchSettings.json` (borrado). La coincidencia es exacta.

### MuMain — `sven-n/MuMain`

Base: **`685936c10`** (2026-07-22, merge del PR #530 "fix/options-resolution-live-apply").

| Commit de upstream | Archivos distintos (sin `src/ThirdParty`) |
|---|---|
| `2c708c237` (#528, 21/07) | 66 |
| `9df0d7480` (#529, 22/07) | 65 |
| `05eae5d7b` (#531, 22/07) | 60 |
| **`685936c10` (#530, 22/07)** | **59** |
| `5cf177326` (#543, 04/08) | 60 |
| `1a678b308` (#544, 07/08) | 156 |

Los 59 archivos son trabajo local hecho antes del import, no cambios de upstream:
la escopeta del Elfo (modelo CC0, `ElfShotgun.*`, `tools/export_cc0_shotgun_to_smd.py`),
el medidor de experiencia (`ExperienceRateTracker`, `ExperienceRateWindow` y su test),
la barra de vida del objetivo, efectos ambientales, cambios en opciones y
`GameConfig`, y la limpieza de archivos (`.gitmodules`, `.idea`, scripts del
in-game shop, `NpcName_*.txt`). El siguiente commit de upstream (#543, 04/08) ya está
fuera: el import fue el 24/07 y entre el 22/07 y el 04/08 upstream no mergeó nada.

Los submódulos de upstream (SDL, SDL_mixer, imgui) están copiados como archivos dentro
de `MuMain/src/ThirdParty/` en vez de como submódulos.

### ¿Trajimos algo de upstream después del import?

No. Ningún mensaje de commit de `dev` o `feature/wiki` menciona upstream, cherry-picks
ni PRs de los repos originales, y de los archivos que cambiamos nosotros y upstream a la
vez, solo uno quedó idéntico a la versión actual de upstream
(`OpenMU/docs/Packets/C1-1B-MagicEffectCancelRequest_by-client.md`, un doc de paquete
generado). Todo lo que tenemos de upstream es lo del 22/07.

## 2. Cuánto avanzó upstream

| | OpenMU | MuMain |
|---|---|---|
| Merges en `main` desde la base | 587 | 403 |
| Commits totales | ~2.420 | ~5.090 |
| Archivos cambiados (sin ThirdParty) | 4.765 | 4.536 |
| Último commit revisado | `e5671442` (24/11) | `b0d35a7e` (25/11) |
| Versiones publicadas | v0.10.0 (28/10), v0.10.1, v0.11.0 (02/11) | v1.48.0 |

## 3. Qué cambió en OpenMU (servidor)

**Contenido de juego nuevo**
- Castle Siege completo: modelo de datos, registro y marcas, corona e interruptores,
  impuestos y economía, máquinas de guerra, panel de administración, minimapa.
- Eventos nuevos: Doppelganger, Raklion (Selupan), Imperial Guardian, Illusion Temple,
  y Gens (unirse, zona de batalla, contribución, reglas de party/guild, chat, premios mensuales).
- Master trees terminados para Elfo, Summoner y Rage Fighter.
- Items: Golden Archer, cash shop, items que expiran, talismanes, reset fruits,
  cajas doradas/plateadas, Lucky Coin, sets ancient del RF, horseshoe, etc.
- Spawns y stats de monstruos de Season 6 para Devias, Noria, Elvenland y el resto
  de los mapas de campo (#1481, #1529).

**Bots**: comportamiento, party, venta de loot, chat entre bots, anti kill-steal.

**Administración / infra**
- Admin panel: 2FA con TOTP, API keys, backup export/import, visor de logs,
  configuración de drops en una página, editor de mapas con export/import,
  livemap con zoom y números de daño.
- Integración con Discord (webhooks, bot, chat bridge, comandos GM).
- Servidor MCP para administración (#1289, #1296).
- Despliegue distribuido con OpenTelemetry; Azure Pipelines reemplazado por
  GitHub Actions; postgres fijado en 18.
- Muchas mejoras de performance en la persistencia (modelos compilados de EF,
  generadores de código, Mapster reemplazado).
- Sistema de updates con versionado de configuración (#1015, #1027, #1272).

**Localización**: chino simplificado, alemán, portugués, y **español** (#1578).

**Arreglos**: cientos de fixes de items, trade (incluido un robo de items por trade),
crafting, skills, movimiento, anticheat y concurrencia.

## 4. Qué cambió en MuMain (cliente)

Acá el cambio es de arquitectura, no solo de funciones:

- **Renderer nuevo.** Upstream pasó de OpenGL de modo inmediato a SDL_GPU
  (Vulkan/Metal/D3D) con skinning en GPU (#544 y siguientes). En la base había 75
  usos de `glBegin`; en upstream hoy quedan 6. **Nuestro `dev` sigue en el renderer viejo**
  (75 `glBegin`, sin `GpuDevice`).
- **UI con RmlUi.** Upstream adoptó RmlUi para la interfaz (155 archivos `.rml`).
  Nosotros hicimos nuestra propia UI HTML/React (`MuMain/src/frontend/html-ui`).
  Son dos caminos distintos para el mismo problema.
- **Datos en vez de código.** Items, tooltips, opciones de items, buffs
  (`Data/Buffs/Buffs.json`), monstruos, NPCs, warps, sonidos y efectos ahora salen de
  archivos de datos, con ventanas de editor para cada uno. Nosotros tocamos varias de
  esas partes en código (skills, buffs, carga de skills).
- **Editor (MuEditor)** en su propia ventana, con Item Sync contra OpenMU,
  editores de colores, looks, efectos, monstruos y server list.
- **Gráficos**: FXAA, FSR 1, luces y sombras mejoradas, texture packs, fullscreen
  sin bordes, modelos de jugador mejorados.
- **Red**: reconexión sin cerrar el juego, relay por WebSocket, ping, definiciones
  de paquetes 0.10.1.
- Builds para Linux y macOS, CI nuevo, tests dentro del juego con un socket de control.

## 5. Dónde chocan nuestros cambios con los de upstream

| | OpenMU | MuMain |
|---|---|---|
| Archivos que cambiamos nosotros desde el import | 736 | 678 |
| Archivos que cambió upstream | 4.765 | 4.536 |
| **Tocados por los dos** | **321** | **282** |

**OpenMU**, por carpeta: `Persistence/Initialization` (37), `GameLogic/PlayerActions` (36),
`GameServer/RemoteView` (28), `Web/Map` (16), `Persistence/EntityFramework` (15),
`Network/Packets` (12). Los más grandes:
- `Network/Packets/*Packets*.cs` y `*.xml`: generados desde el XML. Hay que juntar los
  XML a mano y volver a generar los `.cs`, no resolver conflictos en el código generado.
- `GameLogic/Player.cs` (upstream lo partió en varias clases, #870/#882/#884),
  `DroppedItem.cs`, `MoveItemAction.cs`, `ItemPriceCalculator.cs`.
- Migraciones de EF: tenemos la nuestra (`20260810120000_AddAutoStatConfiguration`) y
  upstream agregó otras; el `EntityDataContextModelSnapshot.cs` hay que regenerarlo.
- Inicialización de Season 6 (`Weapons.cs`, clases de personaje): nuestros cambios de
  balance contra los datos nuevos de S6 de upstream.

**MuMain**, por carpeta: `source/UI` (103), `GameLogic` (22), `GameShop` (19), `Engine` (15),
`Dotnet` (12), `Network` (11). Los más grandes:
- `Localization/Game.*.resx`: el tamaño de nuestro lado (~12.900 líneas en cada idioma)
  parece cambio de finales de línea, no de contenido. Se resuelve normalizando primero.
- `UI/Legacy/UIWindows.cpp`, `UIControls.cpp`, `NewUIMainFrameWindow.cpp`,
  `NewUICharacterInfoWindow.cpp`, `NewUISystem.cpp`, `NewUIInventoryCtrl.cpp`,
  `NewUIOptionWindow.cpp`, diálogos de mensaje: los dos lados las cambiaron mucho.
- `Network/Server/WSclient.cpp` y `Engine/Object/ZzzInventory.cpp` (upstream: +11.600 líneas cambiadas).

## 6. Qué recomiendo

1. **OpenMU primero.** Es manejable: 321 archivos en conflicto y la mayoría se resuelve
   regenerando código (paquetes, snapshot de EF). Trae muchos fixes de seguridad y
   estabilidad, y contenido que queremos (Castle Siege, eventos, español).
   Ojo con nuestras versiones de update de la base (`AddWeaponRise` y compañía) contra
   el versionado de upstream: hay que validarlo contra una base de datos existente.
2. **MuMain no se puede "actualizar" con un merge.** Upstream cambió el renderer y la UI;
   juntarlo es elegir: (a) quedarnos en nuestro cliente y traer solo fixes puntuales
   (cherry-pick a mano de lo que sirva, como protocolo y bugs de items), o (b) pasarnos al
   cliente nuevo de upstream y portar nuestras funciones encima (UI HTML, skills, HUD,
   escopeta, medidor de experiencia). La (b) es un proyecto aparte de varias semanas.
3. **El protocolo va junto.** Si actualizamos OpenMU, hay que revisar que nuestro
   cliente siga entendiendo los paquetes que cambiaron (`ServerToClientPackets.xml`
   cambió mucho), aunque el cliente no se actualice.
4. Hacerlo en una rama aparte desde `dev`, sin agregar remotes a los repos originales:
   los clones de upstream quedan fuera del repo (en esta revisión, en el scratchpad).
