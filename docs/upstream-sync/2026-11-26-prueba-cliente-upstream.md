# Prueba del cliente MuMain de upstream contra nuestro servidor (2026-11-26)

Objetivo: comprobar qué pasa si usamos el cliente nuevo de upstream (SDL_GPU/D3D12, RmlUi,
datos en JSON, editor, etc.) contra nuestro servidor OpenMU ya sincronizado, como punto de
partida de la migración "cliente nuevo + nuestras funciones".

## Entorno

- Cliente: `refs/upstream/mumain/main` (b0d35a7e1, 2026-11-25), compilado en un worktree
  descartable `<mumain-upstream>` con los presets `windows-x64` / `windows-x64-release`.
- Servidor: stack `-p upgradetest` (copia de la base real) de `feature/upstream-sync`.
- Cuenta de prueba `qatest1`, personaje `QaKnight` (Dark Knight nivel 1).

## Resultado

| Área | Resultado |
| --- | --- |
| Compilación Release (vcpkg, SDL_GPU, RmlUi) | OK, ~1440 objetos |
| Conexión al connect server | OK solo con `ServerPort=44405` (ver 1) |
| Login | OK solo con versión 3.04.05 (ver 2) |
| Entrar al mundo | Crash hasta corregir el zen de 64 bits (ver 3) |
| Lorencia, HUD RmlUi, vida/maná | OK |
| Inventario, equipo, zen | OK |
| Teleport y monstruos invocados por la API | OK |
| Combate (golpes, "Miss", barra del objetivo) | OK |
| Nuestros items (escopeta 4/25, cartuchos 4/26, orbe 12/75) | No se dibujan (ver 4) |
| Sonidos de interfaz y música | Faltan en los datos de upstream |
| Skills y cooldowns | Sin probar |

## Diferencias encontradas

1. **Puerto.** El cliente de upstream usa `44406` por defecto; nuestro connect server escucha
   en `44405`. En `44406` acepta y corta la conexión sin decir nada.
2. **Versión del cliente.** Nuestro servidor solo acepta la versión `3.04.05`
   (`GameClientDefinition`), la de nuestro cliente. Upstream envía `2.04.04` y el servidor
   responde "New version of game is required".
3. **Zen de 64 bits (crash).** Nuestro protocolo lleva el zen en 64 bits (commit
   `c5358c1f3 feat: migrate Zen to unsigned 64-bit`). El cliente de upstream lee `Gold` como
   `DWORD` en `PRECEIVE_JOIN_MAP_SERVER_EXTENDED`, todos los campos siguientes quedan
   corridos 4 bytes e `InventoryExtensions` toma un valor basura. `CInventoryExtension::Update`
   recorre `m_extensions` fuera de rango y el cliente cae con `0xC0000005` en
   `CInventoryCtrl::Update`. El mismo cambio de 64 bits afecta comercio, baúl, tiendas,
   precios y el mensaje de zen; en la prueba solo se corrigió la entrada al mundo.
4. **Items propios.** Upstream define los items en `Data/Items/GroupNN_*.json`; los nuestros
   no están, así que el cliente ni los dibuja en el piso.
5. **Paquetes propios.** `ShowMapSpawnSpots` (F3-09), `SkillCooldown` (F3-33) e
   `ItemStackedPickupNotice` (F3-54) no tienen manejador en upstream: se ignoran sin error.

## Hallazgo clave para la migración

El cliente de upstream valida sus estructuras y genera su librería .NET (`ClientLibrary`)
contra el paquete NuGet **oficial** `MUnique.OpenMU.Network.Packets`
(`<OpenMuPacketsVersion>` en `MUnique.Client.Library.csproj`, usado por
`tools/gen_wire_sizes.py`). Con nuestro servidor hay que apuntar ambos a **nuestras**
definiciones (`OpenMU/src/Network/Packets/*.xml`). Apuntando el generador a nuestro XML, el
`static_assert` de tamaños detectó la diferencia del zen al compilar: es la herramienta para
encontrar el resto de las diferencias de protocolo.

## Parches temporales usados en la prueba (no versionados)

- `config.ini` del jugador: `ServerPort=44405`.
- `WSclient.cpp`: `Version = {'3','0','4','0','5'}` y `static_assert(sizeof(PRECEIVE_JOIN_MAP_SERVER_EXTENDED) == 96)`.
- `WSclient.h`: `std::uint64_t Gold;` en `PRECEIVE_JOIN_MAP_SERVER_EXTENDED`.
- `src/CMakeLists.txt`: `OPENMU_PACKETS_XML` apuntando a nuestro `ServerToClientPackets.xml`.
- `AppMain.cpp`: filtro de excepciones que escribe la pila simbolizada (solo diagnóstico).
