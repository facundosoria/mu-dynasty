# 12 — Cómo medir y balancear una clase

> **Leé esto antes de tocar la próxima clase.** Es el manual del medidor y, sobre todo, la lista de
> trampas que ya nos hicieron perder tiempo o producir números que parecían medidos y no lo eran.
>
> Se escribió al balancear el **Blade Master** (segunda clase, después de la High Elf). Todo lo que
> dice está verificado contra el código, no recordado.

## El barrido, en una línea

```bash
PVE_BALANCE_CLASSES="High Elf;Blade Master" dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~BuffedTimeToKillHarness
```

⚠️ **El medidor reescribe [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) entero.** Si corrés una
sola clase, borrás los números de todas las demás. Corré siempre la lista completa de clases ya
balanceadas más la nueva.

El ciclo de trabajo es: correr → leer la columna **`Factor`** de "Contra el contrato" → multiplicar el
coeficiente de cada skill por su factor → volver a correr. El daño es **lineal** en el coeficiente, así
que una vuelta suele alcanzar y dos sobran.

---

## 1. El reloj: las animaciones del cliente

El servidor **no** marca el ritmo. Una skill tarda lo que tarda su animación en el cliente:

```
segundos por uso = golpes de animación / (25 × velocidad de reproducción)
```

Mientras una clase no tenga sus animaciones mapeadas en
[`AttackTiming.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/AttackTiming.cs), **el medidor la
saltea**. Eso es a propósito: inventarle una animación produce un número que parece medido.

### Cómo sacar los datos de una clase nueva

1. **Qué acción usa cada skill.** Está en el `switch` de
   [`SkillCast.cpp`](../../MuMain/src/source/GameLogic/Combat/SkillCast.cs), en
   [`ClassAttack.cpp`](../../MuMain/src/source/GameLogic/Combat/ClassAttack.cpp) y en el espejo para
   otros jugadores de [`WSclient.cpp`](../../MuMain/src/source/Network/Server/WSclient.cpp). El
   `default` del switch de `SkillCast.cpp` calcula la acción como
   `PLAYER_ATTACK_SKILL_SWORD1 + skill - AT_SKILL_FALLING_SLASH`, así que hay skills sin `case` propio
   que igual tienen animación.
2. **La velocidad base de esa acción.** `SetAttackSpeed` en
   [`ZzzCharacter.cpp`](../../MuMain/src/source/Engine/Object/ZzzCharacter.cpp) (alrededor de la línea
   1011).
3. **Los golpes de animación.** Salen de `Data/Player/player.bmd`. No hay que adivinarlos: el formato
   está en `BMD::Open2` ([`ZzzBMD.cpp`](../../MuMain/src/source/Render/Models/ZzzBMD.cpp)) y se puede
   leer con un script descartable de veinte líneas:
   - cabecera `BMD` + versión; si la versión es `0x0C`, sigue un `int32` con el tamaño y después el
     bloque cifrado con `MapFileDecrypt` (la clave de 16 bytes está en `ZzzLodTerrain.h`);
   - `Name[32]`, luego `NumMeshs`, `NumBones`, `NumActions` (tres `short`);
   - por cada malla: cinco `short`, y después `NumVertices×16 + NumNormals×20 + NumTexCoords×8 +
     NumTriangles×64` bytes más `32` del nombre de textura (los tamaños salen de la alineación por
     defecto: `ZzzBMD.h` **no** tiene `#pragma pack`);
   - por cada acción: `short NumAnimationKeys` + `bool LockPositions`, y si `LockPositions`,
     `12 × keys` bytes de posiciones.
   - **La prueba de que lo leíste bien**: seguí con los huesos (`1` byte de bandera; si es cero,
     `32` de nombre + `2` + `12 × keys × 2` por acción) y el puntero tiene que terminar **exactamente**
     en el último byte del archivo. Si sobra o falta uno, los golpes que sacaste son basura que parece
     razonable.
4. **Los índices de acción** se cuentan del `enum` que arranca en `PLAYER_SET` en
   [`_enum.h`](../../MuMain/src/source/Core/Globals/_enum.h). Cuidado con los `#ifdef` que hay más
   abajo en ese enum: corren los índices posteriores.

### ⚠️ Trampa 1 — hay animaciones con velocidad FIJA

`SetAttackSpeed` le da a casi todas las acciones `base + velocidad × 0,004`, pero a algunas les asigna
una constante. Del kit del BK son dos:

| Skill | Acción | Velocidad de reproducción |
|---|---|---|
| **Rageful Blow** | `PLAYER_ATTACK_SKILL_FURY_STRIKE` | **0,38 fija** |
| **Strike of Destruction** | `PLAYER_SKILL_BLOW_OF_DESTRUCTION` | **0,30 fija** |

Esas dos tardan **lo mismo desnudas que con toda la party buffeada**: ni la velocidad de ataque ni el
Blade Rhythm las tocan. Rageful Blow son 1,16 s por uso, siempre. Su contrato se paga sólo con daño, y
la clase no gana nada invirtiendo en velocidad para usarlas.

`AttackTiming.AnimationSpeedSource` tiene las tres variantes: `AttackSpeed`, `MagicSpeed` y `Fixed`.

### ⚠️ Trampa 2 — el piso del anti-cheat lee SIEMPRE la velocidad de ataque

`SpeedHackDetectPlugIn` ([línea 146](../../OpenMU/src/GameLogic/PlugIns/SpeedHackDetectPlugIn.cs:146))
usa `Stats.AttackSpeed` para calcular `max(60; 450 − velocidad × 1,2)` ms, **también para las skills que
corren con velocidad de magia**. El medidor lo había estado calculando con la velocidad de magia para
el Multi-Shot de la Elfa, que es la única skill suya que usa la pose de casteo.

**Costo del error**: el Multi-Shot figuraba a 0,30 s por uso cuando el piso real es 0,33. Corregido,
pasó de 47,9 s a 53,8 s — sigue dentro del ±10 % de sus 50 s, así que no hubo que retocarlo, pero el
número anterior era optimista.

### ⚠️ Trampa 3 — un índice de acción mal contado no se nota

Los datos de la Elfa decían que su pose de casteo era la acción **151 con 7 golpes**. Leyendo el
`player.bmd` de verdad: la acción 151 es `PLAYER_SKILL_TELEPORT`, y `PLAYER_SKILL_ELF1` es la **150 con
6 golpes**. Un índice de más, y encima con un número de golpes plausible.

**Costo del error**: el Multi-Shot corría un 17 % más lento de lo que corre.

Por eso el chequeo del punto 3 —terminar exactamente en el último byte— no es opcional.

### ⚠️ Trampa 4 — el cliente tiene su propio enfriamiento

`CSkillManager::CheckSkillDelay`
([`SkillManager.cpp:153`](../../MuMain/src/source/GameLogic/Skills/SkillManager.cpp:153)) rechaza la
skill si `SkillAttribute[skill].Delay > 0` y todavía no venció. Ese dato **no** está en el servidor:
vive en `Data/Local/<idioma>/Skill_<idioma>.bmd`, un archivo de `MAX_SKILLS = 650` registros de 108
bytes, cada uno XOR-eado con `BuxConvert` (`0xFC 0xCF 0xAB`), más un `DWORD` de checksum al final. La
estructura está en `SkillFieldDefs.h`.

Todo el kit del BK y de la Elfa tiene `Delay = 0`, así que hoy no manda nunca — **pero hay que
mirarlo antes de dar por buena una medición**, porque si no es cero, el ritmo real no es el que predice
la animación.

---

## 2. Los combos

Un combo **no es una skill**: es una secuencia de tres, y sólo el golpe final cobra el `ComboBonus`.

- La define `SkillsInitializer.CreateSkillCombos`. Hoy la tiene sólo el Blade Knight, y el Blade Master
  la hereda caminando hacia atrás por `NextGenerationClass` (`Player.DetermineComboDefinition`).
- Paso 1: uno de los cinco básicos. Paso 2: Twisting / Rageful / Death Stab / Strike of Destruction.
  Paso 3 (final): Twisting / Rageful / Death Stab, **distinta de la del paso 2** —
  `ComboStateMachine.BuildStates` deja esa transición afuera a propósito.
- Ventana: `MaximumCompletionTime`, hoy **3 segundos** desde el primer paso.

### Cómo lo mide el medidor

`ComboRotations.cs` declara las rotaciones y `BuffedTimeToKillHarness.MeasureComboAsync` las corre
**con las acciones reales** para que la máquina de estados del servidor decida si el combo completó:
las skills de golpe directo van por `TargetedSkillDefaultPlugin`, las de área por
`AreaSkillAttackAction`. Las dos registran el paso en el combo; ninguna otra ruta lo hace.

⚠️ **Nada de esperas dentro de un ciclo.** Si entre los tres usos hay un `Task.Delay`, la ventana de
3 segundos vence, el combo no completa, y los tres golpes siguen haciendo daño: sale un número que
parece medido y es el de tres skills sueltas.

Contra eso está la columna **`Completados`** del reporte: cuenta los combos que **el servidor anunció**
por `IShowSkillAnimationPlugIn.ShowComboAnimationAsync`. Si no coincide con `Ciclos`, la medición está
mal y el reporte lo marca con ⚠️.

⚠️ **Hay que devolver a todos a su lugar entre ciclo y ciclo.** Los cinco básicos llevan `MovesToTarget`
y `MovesTarget`: el primer golpe camina al personaje encima del bicho y corre al bicho una casilla. Eso
es lo que hace el juego, pero si no se deshace, la distancia que la medición dice estar midiendo se va
corriendo sola.

### El `ComboBonus` es la perilla del combo, y es plana

`dmg += ComboBonus` ocurre **después** del multiplicador de la skill
([`AttackableExtensions.cs:288`](../../OpenMU/src/GameLogic/AttackableExtensions.cs:288)). O sea:
**ningún coeficiente de skill lo toca**. Por eso el orden de afinación es:

1. primero los coeficientes, para que cada skill **suelta** cumpla su fila del contrato;
2. después el `ComboBonus`, que es lo único que queda para llevar el ciclo a sus 30 segundos.

Al empezar valía `0,5 × (Fue + Agi + Ene)`: unos **3.450 de daño plano** en un golpe para un personaje
de 6.840 puntos, o sea **un quinto de la vida del bicho de prueba de un solo golpe**, y mataba en cinco
combos. Quedó en `0,0925`.

Los tres stats pesan igual a propósito: es lo que evita que el combo sea de una sola build.

---

## 3. Las skills de área

### ⚠️ Trampa 5 — el radio de daño no es el alcance

`AreaSkillAttackAction.GetTargetsInRange` usa `AreaSkillSettings.EffectRange`, y **si no hay
`AreaSkillSettings`, cae al `Skill.Range`**. El alcance es "cuán lejos puede estar el objetivo para
poder lanzar"; el radio de daño es otra cosa. El Twisting Slash tenía alcance 2 y por eso repartía a 2
casillas: ahora tiene `EffectRange = 5` y sigue con alcance 2.

### ⚠️ Trampa 6 — algunas skills se centran en el personaje y otras en la casilla apuntada

Lo decide el **cliente**, no el servidor. En `ClassAttack.cpp`:

| Skill | Qué manda como centro |
|---|---|
| Twisting Slash, Rageful Blow | `c->PositionX, c->PositionY` — **la casilla del propio personaje** |
| Strike of Destruction | `TargetX, TargetY` — la casilla apuntada |

Apuntarle al bicho una skill que se centra en el personaje mide un área distinta de la que el juego
pega. Con radio 2 casi no se nota; con radio 5 sí. El medidor tiene la lista en
`BuffedTimeToKillHarness.SelfCentredSkills`.

### Qué vuelve "de área" a una skill

No cuántos golpes tira: **a cuántos monstruos distintos les llega**. La columna `Alcanzados` del spot
de 5 es la que decide. Una skill que tira tres flechas a un solo bicho es de un objetivo con patrón.

Las dos clases balanceadas terminaron con **una sola** skill de área cada una (Multi-Shot y Twisting
Slash), y por la misma razón: cualquier segunda skill que reparta termina siendo mejor que la que tiene
ese trabajo, y entonces la de spot no se usa nunca. El tipo `AreaSkillExplicitTarget` es la salida:
conserva animación, proyectiles y patrón de impactos, pero pega a uno solo.

---

## 4. El coeficiente de daño

Es la única perilla de daño, y funciona así:

```
AddAttributeRelationship(skill, Stats.SkillFinalMultiplier, coeficiente, Stats.SkillMultiplier)
```

`SkillFinalMultiplier`, cuando es mayor que cero, **reemplaza** a `SkillMultiplier` al final del cálculo
([`AttackableExtensions.cs:234`](../../OpenMU/src/GameLogic/AttackableExtensions.cs:234)). El daño es
lineal en el coeficiente, así que la columna `Factor` del reporte **es** el cambio que hay que hacerle.

### ⚠️ Trampa 7 — dos relaciones sobre el mismo atributo se SUMAN

Las relaciones son `AggregateType.AddRaw`. Falling Slash ya tenía una con
`InputOperator.Maximum` y multiplicador 2 (el piso histórico del Rage Fighter y el Dark Lord). Al
agregarle el coeficiente al lado, el atributo quedaba en `max(2; SkillMultiplier) + 0,0212 ×
SkillMultiplier ≈ 2,07`: **el recorte se anulaba entero y en silencio**.

Hubo que sacar la relación vieja. El update para bases existentes hace lo mismo: **borra todas** las
relaciones que apuntan a `SkillFinalMultiplier` antes de agregar la suya, y hay una prueba que verifica
que cada skill queda con exactamente una.

### ⚠️ Trampa 8 — el coeficiente puede no aplicarse en los primeros golpes (bug arreglado)

Esta apareció midiendo al BK y **no era del medidor: era del servidor**. Vale la pena leerla entera porque
es el tipo de cosa que hace que una medición perfecta describa un juego distinto del real.

El sistema de atributos de una skill se arma la primera vez que la skill pega, en
`EnsureSkillAttributes`. La versión vieja hacía:

```csharp
skillAttributes = skillEntry.Attributes = new AttributeSystem([], [], []);  // publica vacío
foreach (var relationship in ...) skillAttributes.AddAttributeRelationship(...);  // recién ahora lo llena
```

O sea: **publicaba el sistema vacío y después lo llenaba**. Un segundo golpe que se resolviera en otro
hilo en esa ventana encontraba `Attributes` distinto de nulo, se lo llevaba sin las relaciones, leía
`SkillFinalMultiplier = 0`, y el cálculo caía al `SkillMultiplier` crudo: **ese golpe pegaba con el daño
sin afinar de la skill**.

No es teórico. El Triple Shot de la Elfa tira sus tres flechas por `Task.Run` (tiene
`DelayPerOneDistance = 50 ms`), así que a quemarropa **los tres impactos salen en paralelo**. Medido:
los primeros golpes pegaban `2378, 2104, 2807, 2673, 2635, 2266` y después se estabilizaba en `75`.
Treinta y dos veces de más, que es exactamente `1 / 0,0313`, el coeficiente del Triple Shot.

Cómo se veía en el reporte: la Elfa de arquería aparecía matando en **9 segundos** una skill contratada
a 30, y sólo a distancia 1. Y **sólo cuando el BK corría antes en el mismo proceso**: con el pool de
hilos frío los tres `Task.Run` se serializaban solos y el primero alcanzaba a terminar de armar el
sistema. Medida sola, la Elfa daba 30,0 s y todo parecía perfecto.

El arreglo es armarlo en un local y publicarlo **recién cuando está completo**
([`AttackableExtensions.cs`](../../OpenMU/src/GameLogic/AttackableExtensions.cs)). Que dos hilos armen
cada uno el suyo y uno pise al otro no molesta: los dos están completos. Lo cuida
[`SkillAttributeInitializationRaceTests`](../../OpenMU/tests/MUnique.OpenMU.Tests/SkillAttributeInitializationRaceTests.cs),
que vigila el `skillEntry.Attributes` mientras se arma y falla si alguna vez se lo ve a medio llenar.

**Lo que hay que llevarse**: un número raro en una sola fila no es ruido. Antes de tocar un coeficiente
para "corregirlo", mirá los impactos uno por uno — `HitRecorder.CollectSamples` los guarda — porque un
promedio esconde perfectamente veinte golpes enormes entre trescientos normales.

### ⚠️ Trampa 9 — hay que darle el coeficiente a las versiones de maestro

Si no, dominar la skill es la forma de sacarse el balance de encima. En base nueva, además,
`AddMasterSkillDefinition` **copia del skill reemplazado** el `SkillType` y una copia de las
`AreaSkillSettings` — así que el radio y el tipo se heredan solos. En una base **existente** no: el
update tiene que tocar las versiones de maestro a mano.

Ojo con las que no existen: `Multi-Shot Streng`, `Multi-Shot Mastery`, `Death Stab Proficiency` y
`Death Stab Mastery` se crean en `InitializeNextSeasonMasterSkills`, **que no llama nadie**. Y el
Uppercut no tiene strengthener.

### ⚠️ Trampa 10 — muchas skills no son de una sola clase

Los cinco básicos, Impale y Twisting Slash los comparten el **Dark Lord** y el **Magic Gladiator**.
Bajarles el coeficiente al balancear al BK les recortó el daño a esas dos clases antes de que les toque
su propio kit. Es aceptable —hoy las siete matan al bicho de referencia en segundos y a todas les va a
pasar lo mismo— pero hay que decirlo, no descubrirlo después.

---

## 5. Lo que el contrato no resuelve todavía

**La build de energía sigue pegando más que la de fuerza.** El `SkillMultiplier` del knight es
`2 + 0,001 × Energía`, y el coeficiente lo multiplica: una build de energía saca un 30-38 % más de daño
por golpe con exactamente el mismo coeficiente. El contrato se verifica contra la build de **fuerza**
(`BalanceContract.ReferenceArchetypeFor`), y la de energía se mide y se informa.

Es el mismo problema que la Elfa tiene con su build de pura agilidad, y **no se resolvió en ninguna de
las dos sesiones**: la perilla por skill no puede arreglar un desbalance que está en la fórmula de la
clase. Cuando se quiera cerrar, el lugar es `SkillMultiplier`, no los coeficientes.

Dato del BK que vale la pena guardar: **con el combo la diferencia entre builds se achica**, porque el
`ComboBonus` es plano y no lo multiplica nada. La build de energía saca +30 % con las skills sueltas y
+16 % con el combo.

---

## 6. Checklist para la próxima clase

1. Mapear sus animaciones en `AttackTiming` (acción, velocidad base, golpes de `player.bmd`, y si la
   velocidad es fija). Chequear el `Delay` del cliente.
2. Agregar sus números de skill a `BalanceSkills`.
3. Escribir su contrato en `BalanceContract` y elegir la build de referencia.
4. Si tiene combo, agregar sus rotaciones a `ComboRotations`.
5. Coeficientes iniciales a ojo en `SkillsInitializer`, correr, ajustar por `Factor`, correr otra vez.
6. Update plug-in espejo + entrada en `UpdateVersion` + pruebas, calcado de
   [`RebalanceBladeMasterKitPlugIn.cs`](../../OpenMU/src/Persistence/Initialization/Updates/RebalanceBladeMasterKitPlugIn.cs).
7. Revisar si el cliente necesita algo: sólo si cambia un **alcance** (el cliente tiene su propia copia
   y dejaría lanzar desde donde el servidor rechaza). El radio de daño, el tipo de skill y los
   coeficientes son del servidor y el cliente no los ve. Si hace falta, va en
   `CustomSkillDefinitions.cpp`.
8. Escribir la sección de la clase en [`02-kits-por-clase.md`](02-kits-por-clase.md) y regenerar
   [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) **con todas las clases ya balanceadas**.
