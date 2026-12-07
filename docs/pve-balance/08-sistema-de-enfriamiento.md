# 08 — Sistema de enfriamiento de skills

> **Estado: implementado, servidor y cliente.** Mecánica general, no atada a una skill: se define una vez
> y queda disponible para cualquier skill de cualquier clase.
>
> Primer uso: **Ice Arrow de la High Elf, 8 segundos** (ver
> [`02-kits-por-clase.md`](02-kits-por-clase.md)). Probado en el juego con `testgm` / `testgmElf`.

## Por qué hace falta construirlo

`CreateSkill` recibe un parámetro `cooldownMinutes`
([SkillsInitializerBase.cs:70](../../OpenMU/src/Persistence/Initialization/Skills/SkillsInitializerBase.cs:70))
y **nunca lo usa**: no aparece en el cuerpo del método, no hay campo de enfriamiento en el modelo `Skill`,
y no hay chequeo en ninguna parte de `GameLogic`.

⚠️ **No era un parámetro olvidado: había 10 skills pasándole valores reales, y no hacían nada.**

| Skill | Enfriamiento que declara |
|---|---|
| Spell of Pursuit | 10 min |
| Abolish Magic | 8 min |
| Invisibility · Spell of Protection · Spell of Restriction · Shield-Burn | 5 min |
| Stun · Swell Mana | 4 min |
| Cancel Stun · Cancel Invisibility | 2 min |

Todas en [SkillsInitializer.cs:185-207](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/SkillsInitializer.cs:185).
O sea que **Stun se puede usar sin parar** aunque su dato diga 4 minutos. Esto no es agregar una función
nueva: es terminar una a medio construir que ya tiene los datos cargados.

Nota aparte: el parámetro está en **minutos**, y los enfriamientos que sirven para balance son de segundos.
Conviene pasar a segundos (o `TimeSpan`) y convertir esos 10 valores existentes.

**Precedente a copiar**: las pociones ya tienen enfriamiento funcionando —
`Player.PotionCooldownUntil` ([Player.cs:596](../../OpenMU/src/GameLogic/Player.cs:596)), consultado en
`RecoverConsumeHandlerPlugIn.cs:74` y `:81`. Mismo patrón: una marca de tiempo en el jugador.
## El hallazgo que lo hace barato

**Todos los usos de skill pasan por un solo método**: `Player.TryConsumeForSkillAsync`
([Player.cs:1643](../../OpenMU/src/GameLogic/Player.cs:1643)). Verificado, sus llamadores son:

| Camino | Archivo |
|---|---|
| Skills de área | `AreaSkillAttackAction.cs:63` |
| Skills de objetivo | `TargetedSkillDefaultPlugin.cs:134` |
| Nova | `NovaSkillStartPlugin.cs:52` y `:85` |
| Soul Barrier | `SoulBarrierStrengSkillAction.cs:71` |
| Summon Party | `SummonPartySkillPlugin.cs:38` |
| Teleport del mago | `WizardTeleportAction.cs:43` y `:72` |

Ese método ya devuelve `bool` y ya es la puerta que rechaza un uso cuando falta maná o AG. **El
enfriamiento es una condición más en el mismo lugar** — no hay que tocar ninguno de los siete llamadores.

## Diseño

### 1. Dato en la skill

Agregar a `Skill` ([DataModel/Configuration/Skill.cs](../../OpenMU/src/DataModel/Configuration/Skill.cs))
una propiedad de enfriamiento **en segundos** (o un `TimeSpan`). Cero o nulo significa sin enfriamiento,
que es el caso de casi todas.

Reemplazar el `cooldownMinutes` muerto de `CreateSkill` por el parámetro nuevo.

⚠️ Es un cambio en el modelo persistido: revisar el generador de `BasicModel` y la configuración de EF.

### 2. Estado en el jugador

Un diccionario por jugador de número de skill al momento en que vuelve a estar disponible. Vive en
`Player`, junto al resto del estado de combate. No se persiste: al reconectar, los enfriamientos se
pierden — es lo aceptable y lo simple.

### 3. El chequeo

En `TryConsumeForSkillAsync`, **antes** de descontar maná y AG:

- si la skill tiene enfriamiento y todavía no venció, devolver `false` sin consumir nada;
- si pasa, después de consumir, anotar el momento de disponibilidad.

Cuidado con el orden: si se descuenta el maná y después se rechaza por enfriamiento, el jugador pierde
maná sin lanzar nada.

### 4. Aviso al cliente

Sin esto, el jugador ve que la skill "no hace nada" y parece un bug. Hay dos niveles:

- **Mínimo**: un mensaje de rechazo, como cualquier otro fallo de requisito.
- **Completo**: un paquete que le diga al cliente cuántos segundos faltan, para que dibuje el enfriamiento
  sobre el ícono. Requiere tocar `MuMain`.

Se puede entregar el mínimo primero y el completo después: el balance ya funciona con el mínimo.

Se entregó el completo. El mínimo quedó como rechazo **silencioso**, no como mensaje: los otros rechazos de
`TryConsumeForSkillAsync` — falta de maná, requisitos — tampoco avisan nada, y un mensaje sólo para el
enfriamiento habría sido la excepción.

### 5. Datos y actualización

- Poner el enfriamiento de Ice Arrow en `SkillsInitializer.cs` (aplica solo a base de datos nueva).
- **Espejo en un update plug-in** más su entrada en `UpdateVersion.cs`, o los servidores existentes no lo
  reciben. Es el mismo patrón de todos los cambios de datos de este repo.

## Qué se construyó

| Pieza | Dónde |
|---|---|
| `Skill.CooldownSeconds`, cero = sin enfriamiento | [`Skill.cs`](../../OpenMU/src/DataModel/Configuration/Skill.cs) |
| `cooldownMinutes` → `cooldownSeconds`, ahora sí se escribe | [`SkillsInitializerBase.cs`](../../OpenMU/src/Persistence/Initialization/Skills/SkillsInitializerBase.cs) |
| Los 10 valores convertidos a segundos + Ice Arrow con 8 | [`SkillsInitializer.cs`](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/SkillsInitializer.cs) |
| Diccionario por jugador, chequeo antes de consumir, marca después | [`Player.cs`](../../OpenMU/src/GameLogic/Player.cs) |
| Columna nueva | `20260817120000_AddSkillCooldownSeconds` |
| Espejo para bases existentes, versión 111 | [`AddSkillCooldownsUpdatePlugIn.cs`](../../OpenMU/src/Persistence/Initialization/Updates/AddSkillCooldownsUpdatePlugIn.cs) |
| Aviso al cliente: paquete `C1 F3 33` | [`ServerToClientPackets.xml`](../../OpenMU/src/Network/Packets/ServerToClient/ServerToClientPackets.xml), [`SkillCooldownPlugIn.cs`](../../OpenMU/src/GameServer/RemoteView/Character/SkillCooldownPlugIn.cs) |
| Recepción y estado en el cliente | `SkillCooldownNotice.{h,cpp}`, `SkillCooldownReceiver.{h,cpp}` |
| Un solo `ResolveSkillSlotCooldown` que leen las dos interfaces | [`NewUIMainFrameWindow.cpp`](../../MuMain/src/source/UI/NewUI/HUD/NewUIMainFrameWindow.cpp) |
| Barrido radial + segundos en el HUD React, con las tres variantes guardadas | [`bottom-hud-cooldown.ts`](../../MuMain/src/frontend/html-ui/src/bottom-hud-cooldown.ts) |
| El cliente tampoco deja lanzarla | `CSkillManager::CheckSkillDelay` |
| Pruebas | `SkillCooldownTests.cs`, `AddSkillCooldownsUpdateTests.cs`, `bottom-hud-cooldown.test.ts`, `skill_cooldown_tests.cpp` |

El enfriamiento se limpia al salir del personaje, y el chequeo está antes del descuento de maná y AG, así
que un uso rechazado no cuesta nada. La prueba `RejectedSkillDoesNotConsumeManaAsync` cuida ese orden.

Un detalle que no estaba en la especificación y que hacía falta: **una master skill que reemplaza a una
regular ocupa su lugar en la lista de skills** — al aprender Ice Arrow Strengthener, Ice Arrow desaparece y
el cliente manda el número de la master. Sin copiarle el enfriamiento, dominar la skill era la forma de
sacárselo de encima. Se copia junto al resto del comportamiento heredado, en `AddMasterSkillDefinition`.

Otros dos que sólo aparecieron probándolo en el juego: el HUD viejo no mostraba nada, porque leía sólo el
retardo local del cliente; y con la skill enfriándose el personaje hacía igual el gesto de lanzarla, porque
`CheckSkillDelay` tampoco miraba el enfriamiento del servidor. Los dos leen ahora el mismo resolver, así
que las dos interfaces no pueden discrepar.

## Qué NO hace esta versión

- No comparte enfriamiento entre skills (cada una el suyo).
- No sobrevive a la reconexión.
- No tiene reducción de enfriamiento por stats ni por items. Si algún día se quiere, el lugar natural es un
  atributo tipo `CooldownReduction` aplicado al leer el valor de la skill.

## Riesgo a tener en cuenta

**Un enfriamiento pesa mucho más en PVP que en PVE.** En PVE, si una skill está enfriándose se usa otra y
casi no se nota; en PVP, ocho segundos sin la skill de control deciden la pelea. Cada enfriamiento que se
agregue es una decisión de PVP aunque se tome pensando en PVE.
