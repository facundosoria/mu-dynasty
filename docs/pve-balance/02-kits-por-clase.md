# 02 — Kits por clase

> **Este es el documento de trabajo del balance de skills.** Se completa **una clase por sesión**.
> Abrí un chat nuevo, decí qué clase vas a definir, y pedí que se lea este archivo: tiene todo lo que hace
> falta para retomar sin contexto previo.
>
> - Las **reglas globales** están en [`01-builds-y-skills.md`](01-builds-y-skills.md).
> - Los **números medidos** están en [`05-mediciones-offline.md`](05-mediciones-offline.md) (daño por golpe)
>   y [`07-mediciones-area.md`](07-mediciones-area.md) (impactos reales por distancia).
> - El **medidor** se corre con
>   `dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~PveBalanceHarness`.

## El criterio de aceptación

**Todas las clases, cada una con su mejor skill de un solo objetivo y con sus propios buffs puestos,
tienen que matar el mob de prueba en un tiempo casi igual.**

Desarmado en sus cuatro partes, porque cada una tiene consecuencias:

| Parte | Qué implica |
|---|---|
| **su mejor skill de un solo objetivo** | las skills de área no entran en esta comparación. Es el escenario de mini boss |
| **con sus propios buffs** | cada personaje con lo que se da a sí mismo. Ni desnudo ni con los buffs del grupo |
| **el mismo mob de prueba** | Iron Wheel: 17.000 de vida, 215 de defensa, nivel 80 |
| **tiempo casi igual** | se mide en **segundos**, no en daño. Tolerancia ±10 % |

### Ya se puede medir ✅

Las dos cosas que faltaban están hechas:

1. **Los buffs** — el escenario es la party completa, definido en
   [`09-buffs-de-party.md`](09-buffs-de-party.md) y armado con buffeadores reales de cada clase.
2. **El tiempo** — el medidor convierte daño en segundos con la fórmula de animación del propio cliente
   (`golpes de animación / (25 × velocidad de reproducción)`), más el enfriamiento de la skill.

```bash
dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~BuffedTimeToKillHarness
```

Lo que sigue sin estar mapeado son las **animaciones de las otras seis clases**: hay que leer su rama de
`SetPlayerAttack` / `SetPlayerMagic` antes de que sus tiempos signifiquen algo. El medidor las saltea en vez
de inventarles un número.

## Las reglas, en corto

1. **Menos alcance = más daño.** La skill que obliga a acercarse es la referencia al 100 %.
2. **El porcentaje es sobre el tiempo de matar**, no sobre el número de daño. Una skill que pega la mitad
   al doble de velocidad vale 100 %.
3. **Dos escenarios**: spot (varios bichos) y mini boss (uno solo). Cada clase declara una skill para cada
   uno. Estar bien en uno y mal en el otro es especialidad, no desbalance.
4. **Premiar la cercanía, no castigar la distancia.** El molde es Triple Shot: pegado impacta 3 veces, de
   lejos una sola. Lo que no se quiere es que la skill directamente no exista de lejos.
5. **La comparación se hace con los buffs propios de cada clase puestos.** Después, aparte, con todos los
   buffs del grupo.
6. **Sin árbol de maestro, sin alas, sin pets, sin excellent, sin ancient.**

## Estado

> ⚠️ Todo este documento es el **lado ofensivo**: cuánto tarda cada clase en matar. El **lado defensivo**
> —cuánto aguanta cada una y cuánto tiene que pesar el set— está sin resolver y analizado aparte en
> [`11-aguante-y-el-peso-del-set.md`](11-aguante-y-el-peso-del-set.md).

| Clase | Kit | Nota |
|---|---|---|
| High Elf | ✅ **implementado** | kit y números en el juego; medido en [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) |
| Grand Master | pendiente | el más urgente por débil |
| Dimension Master | pendiente | |
| Fist Master | pendiente | el más urgente por roto |
| Blade Master | ✅ **implementado** | kit y números en el juego; medido en [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) |
| Duel Master | pendiente | ya tiene su buff de party (Blade Rhythm) |
| Lord Emperor | pendiente | |

**Referencia de comparación**: mediana de 3.558 de daño por uso, arma T5 común +13, contra Iron Wheel
(17.000 de vida, 215 de defensa), nivel 400 y 15 resets con 6.840 puntos.

---

## High Elf — ✅ IMPLEMENTADO

**Solo arco.** La ruta melé existe en el código pero no es una build soportada.

El kit está **en el juego** y **medido en segundos** con toda la party buffeada
([`09-buffs-de-party.md`](09-buffs-de-party.md) es el escenario, [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md)
la medición). Cada skill cumple su contrato dentro del ±10 %:

| Skill | Rol | Alcance | Objetivo | **Medido** | Coeficiente de daño |
|---|---|---|---|---|---|
| **Triple Shot** | un objetivo *(referencia)* | 6 | 30 s *(a quemarropa)* | **30,0 s** ✅ | 0,0313 |
| **Ice Arrow** | un objetivo + control | **6** | 40 s | **40,0 s** ✅ | 1,322 |
| **Penetration** | un objetivo, a distancia | 6 | 40 s | **42,1 s** ✅ | 0,0666 |
| **Multi-Shot** | **spot — la única de área** | **3** | 50 s | **48,8 s** ✅ | 0,0472 |
| **Starfall** | — | — | **fuera de la clase** | — | — |

**Tres de un objetivo y una de área.** Triple Shot, Ice Arrow y Penetration son `AreaSkillExplicitTarget`: le
pegan sólo al bicho que el jugador eligió. La única que reparte es Multi-Shot, y por eso es la que cobra más
segundos por objetivo.

Medido con la build **arquería** (0,7 agilidad / 0,3 fuerza), nivel 400, 15 resets, arco T5 común +13,
contra Iron Wheel (17.000 de vida), con los buffs de una party completa.

**El coeficiente es la única perilla**: multiplica `SkillFinalMultiplier`, que se aplica al final del cálculo,
así que el daño de la skill es lineal en él. Viven en
[`SkillsInitializer.cs`](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/SkillsInitializer.cs)
(`ElfSkillCoefficients`), y las versiones de maestro heredan el mismo, para que dominar una skill no sea la
forma de sacarse el balance de encima.

> **El coeficiente del Multi-Shot cambió después de cerrar la clase**, de 0,0427 a 0,0472. No es un
> rebalanceo: el medidor calculaba el piso del anti-cheat con la velocidad de **magia**, y el servidor lee
> siempre la de **ataque** — para toda skill, corra con pose de casteo o no. El Multi-Shot es la única skill
> medida que usa la pose de casteo, así que la corrección movió esa fila y ninguna otra: tarda 0,33 s por uso
> y no 0,30, o sea que siempre fue más lenta de lo que decía el número. Ver la Trampa 2 de
> [`12-como-medir-una-clase.md`](12-como-medir-una-clase.md).

### El área, medida (spot de 5 monstruos)

El contrato de arriba es **por objetivo**. Lo que vuelve de área a una skill es a cuántos les llega, y eso se
mide aparte: 5 monstruos en cruz a 2 casillas del personaje, apuntando al del centro.

| Skill | Alcanzados | Impactos/uso | Limpiar el spot | Seg/monstruo | Rendimiento |
|---|---|---|---|---|---|
| **Multi-Shot** | **5 de 5** | 4,92 | **48,4 s** | 9,7 s | **5,0x** |
| **Penetration** | 1 de 5 | 0,99 | 209,5 s | 41,9 s | 1,00x |
| **Triple Shot** | 1 de 5 | 0,99 | 456,6 s | 91,3 s | 0,33x |

**Multi-Shot es la única que reparte**, y le llega a los 5 del racimo: limpia el spot en 48 s, lo mismo que
tarda en matar a uno solo, o sea **9,7 s por monstruo contra los 30 de Triple Shot**. Rinde 5,0x. Ese es el
premio de la skill de spot, y es lo que hace que contra un grupo nadie use otra cosa.

**Las otras tres le pegan a uno solo**, que es el diseño: contra un grupo son la peor opción y contra un mob
duro son la mejor. Triple Shot rinde 0,33x en el spot porque a 2 casillas ya no entran sus tres flechas.

> **Por qué Penetration también pasó a un objetivo.** Medida como skill de línea alcanzaba **5 de 5** y limpiaba
> el spot en 41 s — más rápido que Multi-Shot, que es la que tiene ese trabajo. No era un error de medición: su
> frustum mide ±1,1 casillas de ancho por 8 de largo, así que un racimo normal le entraba entero, y encima está
> contratada a 40 s contra los 50 de Multi-Shot. En vez de angostarle la línea o invertir los contratos, la
> clase quedó con **una sola** skill de área.

### Qué se cambió, exactamente

| Cambio | Dónde |
|---|---|
| **Triple Shot** pasa a `AreaSkillExplicitTarget`: conserva sus 3 flechas y su cono, pero pega a uno solo | `SkillsInitializer` |
| **Penetration** pasa a `AreaSkillExplicitTarget` también: su línea le entraba entera a un racimo y la volvía una segunda skill de spot, más rápida que la que tiene ese trabajo | `SkillsInitializer` |
| **Multi-Shot** baja de alcance 6 a **3** (y el cono de 7 a 4) | `SkillsInitializer` + cliente |
| **Ice Arrow** baja de alcance 8 a **6**; su congelamiento pasa de 5 s a **3 s** | `SkillsInitializerBase` |
| **Starfall** sale de la clase y se les quita a las Elfas que ya la tenían | update 121 |
| **Heal, Greater Defense y Greater Damage** escalan con `(Fue + Agi + Vit + Ene)` en vez de sólo Energía | `ElfBuffScaling` |
| Los cuatro coeficientes de daño | `SkillsInitializer` |
| Espejo para bases existentes | [`RebalanceHighElfKitPlugIn.cs`](../../OpenMU/src/Persistence/Initialization/Updates/RebalanceHighElfKitPlugIn.cs), `UpdateVersion.RebalanceHighElfKit = 121` |
| Alcances y clase de Starfall en el cliente | `CustomSkillDefinitions.cpp` |

**Control de Ice Arrow**: congelamiento 3 s, no deja teletransportar al mago, enfriamiento 8 s. Las tres
piezas están hechas: el congelamiento usa `Stats.IsFrozen`, el bloqueo de teleport ya salía gratis porque
`WizardTeleportAction` lista ese efecto entre los que lo impiden, y el enfriamiento se construyó en
[`08-sistema-de-enfriamiento.md`](08-sistema-de-enfriamiento.md).

### Lo que hay que saber para leer estos números

1. **El recorte fue enorme y era el contrato, no un error.** Antes de esto la Elfa buffeada mataba al Iron
   Wheel en **1,5 segundos** con Triple Shot. El contrato pide 30, así que el daño se dividió por ~20. Cuando
   le toque a las otras seis clases les va a pasar lo mismo: hoy todas matan al mob de referencia en segundos.
2. **Triple Shot se mide a quemarropa**, donde entran sus tres flechas. De lejos entra una y tarda ~98 s. Eso
   es el patrón "premiar la cercanía", no un desbalance.
3. **Multi-Shot corre con velocidad de magia**, no de ataque: el cliente la manda por `SetPlayerMagic`. Por eso
   es la skill más rápida del kit en usos por segundo aunque sea la que menos pega.
4. **Casi 1.000 de daño plano por golpe viene de Greater Damage.** Al escalar con los cuatro stats, el buff
   pasó de +5 a +992 para una Elfa de arquería. Es la mitad del daño de un golpe de Triple Shot.
5. **La build de pura agilidad mata un 15-20 % más rápido** que la de arquería. Es la misma clase con otro
   reparto de puntos: agilidad le da daño *y* velocidad. Cuál es la build oficial es decisión del WP1.

---

## Grand Master — PENDIENTE

**El más débil del juego.** 1.531 de daño por uso contra una mediana de 3.558: **57 % abajo**.

**Causa medida**: su `SkillMultiplier` es la constante **1**, mientras Blade Master, Duel Master y Lord
Emperor tienen **2 + 0,001 x Energía**. No es que elija mal la skill: sus 18 skills caen entre 1.318 y
1.531, un abanico de 17 %.

| Skill | Alcance | Daño/uso | Nota |
|---|---|---|---|
| Hellfire | 4 | 1.531 | área |
| Inferno | 4 | 1.499 | área |
| Decay | 6 | 1.487 | área |
| **Evil Spirit** | 7 | d1: 2.052 · **d7: 257** | área · se cae con la distancia |
| **Twister** | 6 | d1: 1.728 · **d5: 288** | área · se cae con la distancia |
| **Flame** | 6 | d1: 1.519 · **d5: 61** | área · **roto de lejos** |
| **Cometfall** *(maestría "Blast")* | **3** | **1.442** | la de menor alcance y NO la que más pega |
| Aqua Beam · Ice Storm | 6 | ~1.460 | área |
| Lance · Nova | 6 | ~1.480 | |
| Poison · Meteorite · Lightning · Fire Ball · Ice · Power Wave · Energy Ball | 6 | 1.318-1.345 | básicas |

**A resolver**: subirle el piso a la clase entera · elegir la referencia de corta distancia (Cometfall es
la candidata natural, alcance 3) · suavizar la caída por distancia de Flame, Twister y Evil Spirit para
que premien la cercanía en vez de anularse de lejos.

Build medida: 100 % Energía (5.540). La variante con agilidad (50/50) pega **811**, casi la mitad.

---

## Dimension Master (Summoner) — PENDIENTE

1.482 de daño por uso: **58 % abajo de la mediana**, misma causa que el mago (`SkillMultiplier` = 1).

**Desbalance interno**: sus skills de Curse pegan **la mitad** que las de Wizardry, saliendo las dos de
Energía.

| Skill | Alcance | Daño/uso | Tipo |
|---|---|---|---|
| Lightning Shock | 6 | 1.482 | Wizardry · área · 5-12 impactos por uso |
| Lance | 6 | 1.472 | Wizardry |
| Chain Lightning | 6 | 1.439 | Wizardry · área |
| Drain Life | 6 | 1.376 | Wizardry · área |
| Meteorite · Fire Ball · Ice · Power Wave | 6 | 1.325-1.350 | Wizardry |
| **Pollution** | 6 | **864** | Curse · área · 4-8 impactos |
| **Requiem** | 6 | **837** | Curse · área |
| **Explosion** | 6 | **782** | Curse · área |

---

## Fist Master (Rage Fighter) — PENDIENTE

**Roto: mata al bicho de referencia de un solo uso.**

| Build | Mejor skill | Daño/uso | Delta mediana |
|---|---|---|---|
| **vitalidad** | Phoenix Shot | **16.395** | **+361 %** |
| energía | Dragon Roar | 8.915 | +150 % |
| fuerza | Phoenix Shot | 6.367 | +79 % |
| fuerza-agi | Dark Side | 3.412 | -4 % |

**Causa medida, son dos cosas que se multiplican**:

1. Sus skills cobran `SkillFinalMultiplier = VitalitySkillMultiplier = 0,5 + 0,001 x Vitalidad`
   ([FixSkillMultipliersPlugIn.cs:208](../../OpenMU/src/Persistence/Initialization/Updates/FixSkillMultipliersPlugIn.cs:208)).
   Con 6.240 de Vitalidad vale **x6,74**; con 700, x1,2.
2. Cinco de sus skills declaran **4 impactos por uso**.

| Skill | Alcance | Impactos | Daño/uso (fuerza) |
|---|---|---|---|
| Phoenix Shot | 4 · área | **4** | 6.367 |
| Killing Blow | 2 | **4** | 6.354 |
| Chain Drive | 4 | **4** | 6.343 |
| Beast Uppercut | 2 | **2** | 3.177 |
| Dragon Roar | 3 · área | **4** | 2.700 |
| Falling Slash | 3 | 1 | 2.605 |
| Dragon Slasher | 4 | 1 | 2.036 · **x3 extra contra monstruos** |
| Dark Side | 4 | 1 | 2.020 |
| Charge | 4 | 1 | 1.765 |

---

## Blade Master (Dark Knight) — ✅ IMPLEMENTADO

**La referencia de esta clase no es una skill: es el combo.** Es lo que la distingue de las otras seis, y
por eso todas sus skills sueltas están contratadas más lentas que el ciclo de tres teclas: combear tiene
que ser la forma de pelear, y apretar una sola tecla el recurso de emergencia.

El kit está **en el juego** y **medido en segundos** con toda la party buffeada
([`09-buffs-de-party.md`](09-buffs-de-party.md) es el escenario,
[`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) la medición). Build de referencia: **fuerza**
(100 % Fuerza), nivel 400, 15 resets, Dark Breaker común +13, contra Iron Wheel (17.000 de vida).

| Skill | Rol | Alcance | Objetivo | **Medido** | Coeficiente |
|---|---|---|---|---|---|
| **Combo → Death Stab** | un objetivo *(referencia)* | 2-3 | **30 s** | **31,4 s** ✅ | — |
| **Combo → Rageful Blow** | un objetivo *(referencia)* | 2-3 | **30 s** | **28,9 s** ✅ | — |
| **Combo → Twisting Slash** | un objetivo, reparte en el final | 2-3 | **30 s** | **30,8 s** ✅ | — |
| **Rageful Blow** | un objetivo *("wind strike")* | 3 | 35 s | **38,1 s** ✅ | 0,1038 |
| **Twisting Slash** | **spot — la única de área**, radio **5** | 2 | 50 s | **51,2 s** ✅ | 0,0753 |
| **Death Stab** | un objetivo, final de combo | 2 | 45 s | **44,9 s** ✅ | 0,0420 |
| **Strike of Destruction** | un objetivo, a distancia | 5 | 60 s | **58,8 s** ✅ | 0,0776 |
| **Crescent Moon Slash** | un objetivo, secundaria | 4 | 60 s | **60,0 s** ✅ | 0,0281 |
| **Impale** | un objetivo, secundaria | 3 | 60 s | **60,1 s** ✅ | 0,0378 |
| **Fire Breath** | un objetivo, secundaria | 3 | 60 s | **60,2 s** ✅ | 0,0292 |
| **Slash · Cyclone · Lunge · Falling Slash · Uppercut** | combustible del combo | 2-3 | 90 s | **84,4-96,4 s** ✅ | 0,0212 |

Los cinco básicos comparten coeficiente y sus tiempos se abren entre 84,4 y 96,4 s porque sus animaciones
son distintas (Falling Slash tiene 8 golpes contra 7, y las velocidades base van de 0,24 a 0,30). Los
cinco entran en el ±10 % de los 90 s, así que no hacía falta darles cinco coeficientes.

### El combo: qué es y cómo se afina

Un combo son **tres teclas dentro de 3 segundos**: uno de los cinco básicos, después Twisting Slash /
Rageful Blow / Death Stab / Strike of Destruction, y al final Twisting Slash / Rageful Blow / Death Stab
—**distinta de la del paso dos**—. Sólo el golpe final cobra el `ComboBonus`.

El `ComboBonus` **es la perilla del combo, y es plana**: se suma *después* del multiplicador de la skill
([`AttackableExtensions.cs`](../../OpenMU/src/GameLogic/AttackableExtensions.cs)), así que ningún
coeficiente lo toca. Por eso la afinación tiene dos pasos y en este orden:

1. los coeficientes, para que cada skill **suelta** cumpla su fila de la tabla de arriba;
2. el `ComboBonus`, que es lo único que queda para llevar el ciclo a sus 30 segundos.

Valía `0,5 × (Fue + Agi + Ene)` — unos **3.450 de daño plano en un solo golpe** para un personaje de
6.840 puntos, o sea **un quinto de la vida del bicho de prueba**, y mataba en cinco combos. Quedó en
**0,0925**, en [`ClassDarkKnight.cs`](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkKnight.cs).

Los tres stats pesan igual a propósito: es lo que evita que el combo sea de una sola build.

### El área, medida (spot de 5 monstruos)

| Skill | Alcanzados | Impactos/uso | Limpiar el spot | Seg/monstruo | Rendimiento |
|---|---|---|---|---|---|
| **Twisting Slash** | **5 de 5** | 4,87 | **49,0 s** | 9,8 s | **5,2x** |
| Rageful Blow | 1 de 5 | 0,96 | 180,4 s | 36,1 s | 1,01x |
| Strike of Destruction | 1 de 5 | 0,98 | 287,5 s | 57,5 s | 1,01x |

**Twisting Slash es la única que reparte**, y con radio 5 le llega a los 5 del racimo: rinde 5,2x, el
mismo premio que el Multi-Shot de la Elfa. Las otras dos pegan a una sola, que es el diseño.

Contra un grupo, **spamear Twisting Slash rinde más que combear**: el combo reparte sólo en su golpe
final, o sea una vez cada tres teclas. Eso resuelve solo la aparente contradicción de que el combo
terminado en Twisting mate en 30 s y el Twisting suelto en 50: contra **un** monstruo el combo es mejor,
contra **cinco** lo es el Twisting.

### Qué se cambió, exactamente

| Cambio | Por qué | Dónde |
|---|---|---|
| **Twisting Slash** gana `EffectRange = 5` (antes su radio de daño era su alcance, 2) | Es la skill de spot de la clase y a 2 casillas había que meterse adentro del grupo | `SkillsInitializer` |
| **Rageful Blow** pasa a `AreaSkillExplicitTarget` | Contratada a 35 s contra los 50 del Twisting: si además repartía, nadie usaba la skill de área | `SkillsInitializer` |
| **Strike of Destruction** pasa a `AreaSkillExplicitTarget` | Alcance 5 **y** área la volvían una segunda skill de spot, y más lejana que la primera | `SkillsInitializer` |
| Los **once coeficientes de daño**, y el factor del **`ComboBonus`** | El contrato de arriba | `SkillsInitializer` · `ClassDarkKnight` |
| Se saca el `SkillFinalMultiplier` de ×2 con `InputOperator.Maximum` de **Falling Slash** | Se sumaba al coeficiente nuevo sobre el mismo atributo y lo dejaba en ~2,07: anulaba el recorte entero, y en silencio | `SkillsInitializer` |
| Espejo para bases existentes | | [`RebalanceBladeMasterKitPlugIn.cs`](../../OpenMU/src/Persistence/Initialization/Updates/RebalanceBladeMasterKitPlugIn.cs), `UpdateVersion.RebalanceBladeMasterKit = 122` |

**El cliente no se tocó.** Ningún alcance visible al jugador cambió: el radio de daño, el tipo de skill y
los coeficientes son decisiones del servidor y el cliente no los ve. Twisting Slash sigue con alcance 2,
que es lo único que el cliente usa para dejar o no lanzarla.

### Lo que hay que saber para leer estos números

1. **Rageful Blow y Strike of Destruction no aceleran nunca.** Su animación tiene velocidad de
   reproducción **fija** en `SetAttackSpeed` (0,38 y 0,30): ni la velocidad de ataque ni el Blade Rhythm
   las tocan. Rageful Blow son 1,16 s por uso para un personaje desnudo y para uno con toda la party
   buffeada. Su contrato se paga sólo con daño, y la clase no gana nada comprando velocidad para ellas.
2. **Los cinco básicos, Impale y Twisting Slash los comparten el Dark Lord y el Magic Gladiator.** Estos
   coeficientes también les recortaron el daño a esas dos clases, antes de que les toque su propio kit.
   Es el mismo recorte que van a llevarse todas —hoy las siete matan al bicho de referencia en
   segundos— pero les llegó temprano.
3. **La build de energía sigue pegando más que la de fuerza**, entre 16 % (con combo) y 30 % (con skills
   sueltas). Es el problema que ya estaba: `SkillMultiplier = 2 + 0,001 × Energía` y el coeficiente lo
   multiplica. **No se resolvió acá**: la perilla por skill no puede arreglar un desbalance que vive en
   la fórmula de la clase. Con el combo la diferencia se achica porque el `ComboBonus` es plano.
4. **La build fuerza-agi cumple los tres combos** (+2,8 % a +4,3 %) y se queda corta en las skills
   sueltas: cambia daño por velocidad, y el combo la premia.

### Un bug del servidor que apareció midiendo esto

`EnsureSkillAttributes` publicaba el sistema de atributos de una skill **vacío** y recién después lo
llenaba con sus relaciones. Un segundo golpe que se resolviera en otro hilo en esa ventana se lo llevaba
sin el coeficiente y pegaba con el **daño sin afinar** —treinta y dos veces de más para el Triple Shot de
la Elfa—. Estaba en el juego, no en el medidor. Está arreglado y cubierto por
[`SkillAttributeInitializationRaceTests`](../../OpenMU/tests/MUnique.OpenMU.Tests/SkillAttributeInitializationRaceTests.cs);
el detalle completo está en [`12-como-medir-una-clase.md`](12-como-medir-una-clase.md).

---

## Duel Master (Magic Gladiator) — PENDIENTE

Tiene las 14 skills mágicas del mago **y** 14 físicas.

| Build | Mejor skill | Daño/uso |
|---|---|---|
| fuerza | Flame Strike | 3.565 |
| energía | Hellfire | 3.087 |
| híbrida | Flame Strike | 2.797 |
| fuerza-agi | Flame Strike | 2.413 |
| energía-agi | Hellfire | 1.922 |

**Problema**: la híbrida queda **peor que las dos puras**: repartir no compensa, aunque la Energía alimente
daño físico y mágico a la vez (`MinPhys = Fue/6 + Ene/12`, `MinWiz = Ene/9`).

Físicas: Flame Strike (3 · área · 3.565) · Fire Slash (2 · área · 3.377) · Spiral Slash (5 · 3.355) ·
Power Slash (5 · área) · Twisting Slash · Impale · Slash · Cyclone · Uppercut · Lunge · Falling Slash ·
Mana Rays (6).
Mágicas: las del Grand Master menos Decay, Ice Storm y Nova, más Gigantic Storm (6 · área).

**Doppelganger Self Explosion** aparece como la mejor de la build de energía (3.136) pero es una skill de
evento: decidir si entra al balance o se excluye.

### Blade Rhythm — el buff de party que le faltaba (HECHO)

Era la única clase sin nada que aportar a un grupo. **Blade Rhythm** (skill 271, efecto 156) se lanza una
vez y alcanza a toda la party visible, como el Swell Life del Blade Master, y multiplica **velocidad de
ataque y de magia** hasta **+30 %** durante hasta **60 s**.

Sigue la Regla 3 de [`01-builds-y-skills.md`](01-builds-y-skills.md): potencia y duración escalan con
`Fue + Agi + Vit + Ene` con el **mismo peso**, así que la build de fuerza buffea igual que la de energía y
la híbrida no queda castigada por repartir.

| | Fórmula | Personaje de referencia (S ≈ 6.960) |
|---|---|---|
| Potencia | `0,05 + S / 28.000`, tope `0,30` | ≈ +29,9 % |
| Duración | `20 + S / 175` s, tope `60` | ≈ 59,8 s |

Se aprende con el **Orb of Blade Rhythm** (grupo 12 nº 86, nivel 120), igual que el Blade Master aprende
Swell Life con el Orb of Greater Fortitude.

**Para la medición**: esto cambia el escenario de la Regla 2 (grupo buffeado) para **todas** las clases, no
solo para el Duel Master — un 30 % de velocidad es un 30 % más de usos por minuto para toda la party. Hay
que volver a correrla cuando exista.

---

## Lord Emperor (Dark Lord) — PENDIENTE

| Build | Mejor skill | Daño/uso |
|---|---|---|
| fuerza (70 Fue / 30 Com) | Earthshake | **4.212** |
| comando (40 Fue / 60 Com) | Earthshake | 3.905 |
| fuerza-agi (60/40) | Earthshake | 3.035 |

**Problema principal**: **Earthshake tiene alcance 10, es de área, declara 9 a 15 impactos por uso y es de
las que más pega del juego.** Según la regla de "menos alcance = más daño" debería ser la que menos pega de
todas. Es la violación más grande del principio.

| Skill | Alcance | Daño/uso (fuerza) |
|---|---|---|
| **Earthshake** | **10** · área | **4.212** |
| **Electric Spike** | **10** · área | 3.042 |
| Fire Blast | 6 | 2.701 |
| Fire Scream | 6 · área | 2.642 |
| Fire Burst | 6 | 2.548 |
| Force Wave | 4 | 2.384 |
| Force | 4 | 2.253 |
| Chaotic Diseier | 6 · área | 2.217 |
| Slash · Cyclone · Uppercut · Lunge · Falling Slash · Explosion | 2-3 | ~1.800 |

**El cuervo no está medido.** Es daño propio de la clase que el medidor ignora, así que las tres filas
subestiman al Dark Lord, y más la build de comando.

---

## Pendientes que no son de una clase

| Qué | Estado |
|---|---|
| Medir **con buffs propios** puestos | falta — todo lo medido es sin buffs |
| Medir el escenario de **spot** (varios bichos) | falta — todo lo medido es contra uno solo |
| Aplicar el **combo** en el medidor | ✅ hecho — el medidor corre las tres rotaciones del BK con la máquina de estados real |
| **Velocidad de animación** real | falta — necesita cliente + bicho dummy |
| Sistema de **enfriamiento** de skills | falta — no existe en el servidor |

---

## Aviso sobre el PVP

**El PVP no es un sistema aparte: la fórmula de daño es la misma.** Todo lo que se decida acá se mueve
también en PVP, aunque el PVP se mire mucho después.

Lo único propio del PVP, verificado en `AttackableExtensions.CalculateDamageAsync`:

| Propio del PVP | Compartido con el PVE |
|---|---|
| `AttackRatePvp` / `DefenseRatePvp` (probabilidad de acertar) | divisores stat -> daño |
| `DefensePvp` (defensa que se resta) | `SkillMultiplier` y `VitalitySkillMultiplier` |
| `FinalDamageIncreasePvp` | daño y alcance de cada skill |
| el escudo SD | rise del arma, crítico, excelente |

O sea: **subirle el piso al mago o bajarle el multiplicador al Rage Fighter cambia el PVP igual**. Lo que
se puede corregir sin tocar el PVE son solo las tasas y `DefensePvp`.

Dos cosas concretas que ya arrastran decisión de PVP:

- **Ice Arrow no deja teletransportar al mago** — es una mecánica puramente PVP dentro de un kit definido
  para PVE.
- **El enfriamiento de skills**, cuando se construya, va a pesar mucho más en PVP que en PVE.

No hace falta resolverlo ahora. Sí hace falta que, cuando se abra el balance PVP, se empiece leyendo esto
en vez de suponer que el PVE quedó aislado.

---

## High Elf — decisiones tomadas y pendientes

El kit está cerrado en sus porcentajes y alcances, pero quedan tres cosas sin resolver.

### 1. RESUELTO — se quedaba sin skill de un solo objetivo

Cuáles de sus skills son de área, medido:

| Skill | ¿Área? |
|---|---|
| Triple Shot · Penetration · Multi-Shot | **sí** |
| Starfall | no |
| **Ice Arrow** | no |

Al deshabilitar Starfall, **Ice Arrow queda como su única skill de un solo objetivo, y es la que lleva
enfriamiento de 8 segundos**.

Choca de frente con el criterio de aceptación, que compara clases por su mejor skill de un solo objetivo:
la Elfa quedaría evaluada con una skill usable una vez cada 8 segundos, o con skills de área contra un
objetivo, que es su peor caso. Las dos la dejan mal por diseño, no por balance.

Opciones:

- **no deshabilitar Starfall**, sino bajarla a un porcentaje chico por su alcance 8;
- que **Ice Arrow no lleve enfriamiento** y el control se pague con daño más bajo;
- que **Multi-Shot a 3 pasos** sea también la skill de referencia de un objetivo, aceptando que su
  condición de área no le sume nada en el escenario de mini boss.

### 2. Cuáles buffs se recortan

Hoy tiene 5: Heal, Greater Defense, Greater Damage, Infinity Arrow y Recovery. Al pasar a
`(Fue + Agi + Vit + Ene) / 7` **todas** las Elfas llegan al techo en vez de solo la de Energía, así que la
potencia promedio sube y hay que compensar recortando. Falta decidir cuáles.

### 3. El 100 % en segundos

Los porcentajes son relativos entre skills de la Elfa. Falta el número absoluto: **cuántos segundos tiene
que tardar la referencia en matar al mob**. Ese número es global —lo comparten las siete clases— y todavía
no está fijado.

### 4. Reparto de roles y skills de arma

**Decidido**: Multi-Shot es la skill de **spot (área)**, Triple Shot la de **un solo objetivo**. Con eso la
Elfa cubre los dos escenarios y se resuelve el problema del punto 1.

**Todas las Elfas** tienen que poder aprender las dos. ✅ **Hecho**: Multi-Shot (`MultiShot = 235`) pasó de
`MuseElfAndHighElf` a `AllElfs`. Triple Shot ya era de todas.

> La skill sigue pidiendo **nivel 100**, y el `Crystal of Multi-Shot` (orb 45) pide **nivel 220**. Esos dos
> límites no se tocaron: valen igual para las tres Elfas.

#### ✅ Las skills ya no vienen con el arma — HECHO

Equipar un arma ya no da ninguna skill. Se sacó de **82 armas**; se aprenden con orbs, la mecánica que el
juego ya tenía. Las tres únicas excepciones son los **libros del Summoner**: son los únicos items del grupo
5 que llevan skill, y tanto el cliente como `ItemExtensions.CalculateBookEnergyRequirement` identifican un
libro por exactamente eso.

| Skill | Armas que la traían | Orb nuevo |
|---|---|---|
| Falling Slash · Lunge · Uppercut · Cyclone · Slash | 41 espadas, hachas, mazas y lanzas | 75 · 76 · 77 · 78 · 79 |
| **Triple Shot** | 23 arcos y ballestas | **80** |
| Force Wave | 10 cetros | 81 |
| Killing Blow · Beast Uppercut · Phoenix Shot | 4 guantes RF | 82 · 83 · 85 |
| Power Slash | 5 espadas mágicas del MG | 84 |

**Los ocho orbs que un personaje necesita para poder atacar** (los cinco básicos melé, Triple Shot, Force
Wave y Killing Blow) **se venden**: los siete primeros en Pasi el Mago, Triple Shot en Elf Lala. Los tres
restantes solo dropean, porque reemplazan skills que únicamente venían en un arma de tier alto.

Detalles que salieron al implementarlo y conviene no re-descubrir:

- **El `skillNumber` de `CreateWeapon` sigue existiendo**: no daba solo la skill, también **clasifica el
  arma** (`PowerSlash` = espada mágica del MG, `ForceWave` = cetro del DL, `FallingSlash` = maza del DK) y
  de ahí salen el rise mágico, el `ScepterRise` y el flag `IsMaceEquipped`. En la wiki el campo se llama
  ahora `weaponKindSkill` para que no se lea como "el arma da esta skill".
- **El combo del Blade Knight** exige Slash, Cyclone, Lunge, Falling Slash y Uppercut, y un personaje recién
  creado no arranca con ninguna skill. Por eso los cinco orbs básicos son de nivel 0, baratos y de mercader:
  sin eso el combo no podría existir nunca.
- **Los personajes existentes no pierden nada**: el update recorre los personajes y les otorga como
  aprendidas todas las skills huérfanas que su clase califica, **sin filtro de nivel**. Se prefirió regalar
  de más a sacarle una skill a alguien que la tenía por un arma prestada.
- El update también apaga el `HasSkill` de los items cuya definición ya no tiene skill, para que el cliente
  deje de mostrar un "+Skill" que no hace nada y el mercader deje de cobrarlo.

Implementación: [Orbs.cs](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/Items/Orbs.cs) ·
[Weapons.cs](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/Items/Weapons.cs) ·
[RemoveWeaponSkillsUpdatePlugIn.cs](../../OpenMU/src/Persistence/Initialization/Updates/RemoveWeaponSkillsUpdatePlugIn.cs)
(`UpdateVersion.RemoveWeaponSkills = 112`) ·
[LearnableSkillOrbDefinitions.cpp](../../MuMain/src/source/GameLogic/Items/LearnableSkillOrbDefinitions.cpp)

#### Cómo conservar el patrón de Triple Shot al volverlo de un objetivo

Sus 3 impactos de cerca vienen de sus **3 proyectiles en cono**, que viven en la configuración de área. Si
se lo convierte en `DirectHit` normal, **se pierde esa propiedad**, que es justo la que se quería
conservar.

La salida está en el propio motor: el tipo **`AreaSkillExplicitTarget`** — *"skill de área que solo golpea
al objetivo explícito"*. Conserva la mecánica de distancia, proyectiles e impactos, pero pega a uno solo.
Es el tipo correcto para esta skill.

---

## Resumen: qué quedó decidido de la High Elf

| # | Decisión |
|---|---|
| 1 | **Solo arco.** La ruta melé no es una build soportada |
| 2 | **Multi-Shot**: alcance **3**, skill de **spot** y **la única de área** de la clase |
| 3 | **Triple Shot**: alcance 6, skill de **un solo objetivo**, tipo `AreaSkillExplicitTarget` para conservar sus 3 impactos de cerca |
| 4 | **Penetration**: alcance 6, **de un solo objetivo** (`AreaSkillExplicitTarget`) — su línea cubría un racimo entero y competía con Multi-Shot |
| 5 | **Ice Arrow**: alcance 6, 70 %, congela 3 s, bloquea el teleport del mago, enfriamiento 8 s |
| 6 | **Starfall**: deshabilitada |
| 7 | **Buffs** escalan con `(Fue + Agi + Vit + Ene) / 7` en vez de solo Energía |
| 8 | **Todas las Elfas** pueden aprender Multi-Shot y Triple Shot |
| 9 | **Las skills dejan de venir con el arma**: se aprenden con orbs. Aplica a las 85 armas del juego, no solo a los arcos |

### Lo que sigue abierto

| Qué | Por qué importa |
|---|---|
| **Cuáles buffs se recortan** de los 5 actuales | al escalar con los cuatro stats, todas las Elfas llegan al techo: Greater Damage pasó de +5 a **+992** para una Elfa de arquería. Hoy **no se recortó ninguno**, y el daño de las skills absorbió la diferencia |
| **Cuál build de Elfa es la oficial** | la de pura agilidad mata 15-20 % más rápido que la de arquería; el contrato se verifica contra la de arquería |
| **Qué pasa con las Elfas existentes** | pierden Triple Shot al sacarlo del arco, hasta aprenderlo, y el update 121 les saca Starfall |

✅ **Resuelto**: cuántos segundos es el 100 % (30 s, ver abajo) y cómo medirlos (el escenario de
[`09-buffs-de-party.md`](09-buffs-de-party.md) y el modelo de animación del cliente).

---

## El contrato se mide en SEGUNDOS (reemplaza a los porcentajes)

**Decidido.** Los porcentajes confundían. El contrato de cada skill es **cuántos segundos tarda en matar
al dummy de prueba, con un solo objetivo**.

### Las dos reglas

1. **Base: 30 segundos** es el tiempo correcto para la skill de referencia de cada clase.
2. **Las skills de un solo objetivo tienen que matar más rápido que las de área.** Es lo que hace el
   sistema balanceable: el área compra cantidad de objetivos y lo paga en velocidad por objetivo.

### La palanca disponible es el daño, no la velocidad

⚠️ **`Skill` no tiene campo de velocidad, retardo ni casteo.** El ritmo de cada skill lo marca la
animación del cliente. Del lado del servidor la única palanca para llegar a un tiempo objetivo es el
**daño**; cambiar la velocidad de una skill puntual obliga a tocar MuMain.

### Tabla propuesta para la High Elf

| Skill | Rol | Objetivos | Segundos |
|---|---|---|---|
| **Triple Shot** | boss / un mob duro | 1 | **30** *(referencia)* |
| **Ice Arrow** | un objetivo + control | 1 | 40 |
| **Penetration** | un objetivo, a distancia | 1 | 40 |
| **Multi-Shot** | spot (cono ancho) | muchos | **50** |

> Penetration figuraba acá como "área angosta"; medida contra un racimo le entraba entero y competía con
> Multi-Shot, así que pasó a ser de un solo objetivo. La clase quedó con **una sola** skill de área.

### Por qué 50 y no 45 para Multi-Shot

El número correcto sale de **a partir de cuántos monstruos querés que el área sea la elección obvia**:

| Multi-Shot | Empata con Triple Shot en | A 3 monstruos rinde |
|---|---|---|
| 45 s | 1,5 monstruos | 2,0x |
| **50 s** | **1,7 monstruos** | **1,8x** |
| 60 s | 2 monstruos | 1,5x |
| 90 s | 3 monstruos | 1,0x |

Con 50 s, Multi-Shot ya conviene desde el segundo monstruo y a un spot de 5 rinde 3x — es claramente la
skill de farmeo, pero contra un boss pierde por 66 % contra Triple Shot, así que nadie la usa ahí. Con 45 s
la diferencia contra el boss se achica y empieza a ser una skill que sirve para todo, que es justo lo que
se quiere evitar.

**Es una perilla, no una verdad**: si querés que el área recién convenga con 3 monstruos juntos, el número
es 60 s.

### ✅ Verificado

Estos segundos **ya se miden**: el cronómetro es el modelo de animación del cliente, implementado en
[`AttackTiming.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/AttackTiming.cs) a partir de
`SetAttackSpeed`, `BMD::PlayAnimation` y los golpes de animación de `Player.bmd`. La Elfa cumple los cuatro
tiempos de la tabla dentro del ±10 % — ver [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md).

Falta contrastarlo **con el cliente real** (WP6): el modelo predice el ritmo desde la fórmula, y una prueba
con cronómetro en el juego confirmaría que no hay ningún retardo extra en el camino.
