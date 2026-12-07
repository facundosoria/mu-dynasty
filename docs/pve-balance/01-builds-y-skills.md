# 01 — Builds y skills del test de balance PVE

> **Estado: propuesta, no decisión.** Reemplaza a `01-builds.md` (WP1) y `02-matriz-skills.md` (WP2), que se
> perdieron antes de commitearse. Todo lo que hay acá que sea un **hecho del código** está citado con
> archivo y línea; todo lo que sea una **elección** está marcado como decisión abierta al final.
>
> Los números salen de [`05-mediciones-offline.md`](05-mediciones-offline.md), medidos con arma T5 común
> **+13** contra Iron Wheel. La tabla de arquetipos vive en
> [`BalanceBuilds.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/BalanceBuilds.cs) — editar ahí y
> volver a correr el harness.

---

## El balance son dos escenarios, no uno

**Decidido.** El objetivo no es un solo número por clase, son dos:

| | Escenario | Métrica | Qué premia |
|---|---|---|---|
| **A** | **Spot**: farmear un grupo de monstruos | monstruos por minuto | área, alcance, impactos por uso |
| **B** | **Mini boss**: matar un solo bicho | segundos hasta matarlo | daño concentrado en un objetivo |

Una clase puede estar bien en uno y mal en el otro, y eso **no es un desbalance** — es la especialidad de
cada una. Lo que sí sería un desbalance es que una clase esté mal en los dos, o que domine los dos.

### Lo que esto cambia de lo ya medido

**Todo lo que hay hasta ahora es el escenario B.** Las tablas de
[`05-mediciones-offline.md`](05-mediciones-offline.md) y [`07-mediciones-area.md`](07-mediciones-area.md)
miden contra **un** monstruo. Eso quiere decir que las skills de área están leídas en su peor caso:

- **Multi-Shot de la Elfa: 1.477 contra un objetivo, la peor de su clase.** Contra seis monstruos en un
  cono puede ser la mejor del juego. La tabla actual la condena por algo que es su virtud.
- **Earthshake del Dark Lord declara 9 a 15 impactos por uso** repartidos en un área de 10. Contra un solo
  monstruo se desperdician casi todos.
- **Lightning Shock del Summoner: 5 a 12 impactos.** Mismo caso.

Ninguna de esas tres es mala: están midiéndose en el escenario para el que no fueron hechas.

### Lo que hay que agregar

Una tercera medición: **N monstruos agrupados como en un spot real**, contando daño total por uso y
monstruos muertos por minuto. Sin eso, el escenario A no tiene números y la mitad del objetivo queda sin
medir.

Y una consecuencia para el diseño: **cada clase necesita dos skills declaradas**, no una — su skill de
spot y su skill de boss. Es lo que el WP2 llamaba "rol" (`área-farmeo` contra `principal-corta`), y ahora
tiene un motivo concreto en vez de ser una etiqueta.

## Por qué el daño por golpe no alcanza para decidir

La medición offline contesta "cuánto pega un golpe". El objetivo del plan es "cuánto tarda en matar". Entre
las dos hay tres cosas, y ninguna se ve en la fórmula de daño:

### 1. Un punto de Agilidad no vale lo mismo en cada clase

Verificado en los `Class*.cs`:

| Clase | Velocidad de ataque | Velocidad de magia |
|---|---|---|
| Rage Fighter | Agi/**9** | Agi/9 |
| Dark Lord | Agi/10 | Agi/10 |
| Dark Knight · Magic Gladiator | Agi/15 | Agi/20 |
| Dark Wizard | Agi/20 | Agi/**10** |
| Summoner | Agi/20 | Agi/20 |
| **Fairy Elf** | Agi/**50** | Agi/50 |

Un punto de Agilidad da **5,5 veces más velocidad** a un Rage Fighter que a una Elfa. El arma suma la suya
([Weapons.cs:531](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/Items/Weapons.cs:531)) y, con
dos armas equipadas, se resta la mitad de la suma
([CharacterClassInitialization.cs:131](../../OpenMU/src/Persistence/Initialization/CharacterClasses/CharacterClassInitialization.cs:131)).

**El servidor no marca el ritmo**: solo impone un intervalo mínimo de `max(60; 450 − velocidad × 1,2)` ms
([SpeedHackDetectConfiguration.cs:77](../../OpenMU/src/GameLogic/PlugIns/SpeedHackDetectConfiguration.cs:77)).
Ese techo da entre 2,6 y 3,4 golpes/s para **todas** las builds — o sea que el servidor no discrimina, y
toda la diferencia real de ritmo la pone la animación del cliente. Solo el WP6 la puede medir.

### 2. Una skill puede declarar varios impactos por uso

Killing Blow tiene `damage: 0` pero `hitsPerAttack: 4`
([SkillsInitializer.cs:236](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/SkillsInitializer.cs:236)).
Comparada golpe contra golpe, se lee cuatro veces más chica de lo que es. Todo el kit del Rage Fighter es
así. Por eso la métrica de comparación es **daño por uso**, no daño por golpe.

### 3. El alcance y el área no entran en la cuenta

Contra un solo monstruo, una skill de área rinde por un objetivo. En farmeo rinde por todos los que
alcanza, que es para lo que existe. Y una skill de alcance 2 obliga a caminar hasta el monstruo; una de
alcance 10 no. El caso que lo muestra: Earthshake del Dark Lord llega a **10 casillas** y pega casi lo
mismo que Strike of Destruction, que llega a 5.

---

## Por clase

Cada bloque tiene: las rutas de escalado que **existen en el código**, los arquetipos que se proponen, y la
skill principal propuesta para el test con su alternativa.

### Blade Master (Dark Knight)

`MinPhys = Fue/6` · `MaxPhys = Fue/4` · `SkillMultiplier = 2 + 0,001×Ene`
([ClassDarkKnight.cs:70](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkKnight.cs:70))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| fuerza | 100 % Fuerza | 3.542 | Strike of Destruction |
| energía | 60 % Fue / 40 % Ene | 4.892 | Strike of Destruction |

**La build de energía pega 38 % más que la de fuerza pura.** El `SkillMultiplier` de 0,001 por punto de
Energía vale más que el daño base que se resigna. Es el mismo patrón en todas las clases que lo tienen.

Skill principal: **Strike of Destruction** (alcance 5, área). Alternativa corta: Crescent Moon Slash
(alcance 4, 3.490/4.764) — 1,5 % menos y una casilla menos de alcance.

### Grand Master (Dark Wizard)

`MinWiz = Ene/9` · `MaxWiz = Ene/4` · `SkillMultiplier = 1` **constante**
([ClassDarkWizard.cs:72](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkWizard.cs:72),
[:112](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkWizard.cs:112))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| energía | 100 % Energía | 1.541 | Hellfire (o Decay) |

Una sola ruta. Sus 18 skills caen entre **1.318 y 1.541** — un abanico de 17 %, o sea que da casi igual cuál
use. Es la clase más baja de todas, y no por elegir mal la skill.

Skill principal: **Hellfire** (alcance 4, área, 1.541) o **Decay** (alcance 6, área, 1.486). Decay pega 3,5 %
menos con 50 % más de alcance — para un mago que no quiere que lo toquen, probablemente sea la correcta.
Es una decisión abierta.

### High Elf (Fairy Elf)

`ArcheryMin = Agi/7 + Fue/14` con arco · `MeleeMin = (Fue+Agi)/7` con arma cuerpo a cuerpo
([ClassFairyElf.cs](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassFairyElf.cs))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| arquería | 70 % Agi / 30 % Fue | 3.246 | Starfall |
| melé | 50 % Fue / 50 % Agi | 3.463 | Starfall |

⚠️ **Ojo con este dato**: la build melé da 6,7 % más que la arquera **con la misma skill**, lo cual es
sospechoso. El harness calcula el daño pero **no verifica que la skill sea usable con el arma equipada** —
esa validación vive en el momento de lanzarla, no en la fórmula. Si Starfall exige arco, la fila de "melé"
no es real. **Hay que confirmarlo en el juego antes de sacar conclusiones de la Elfa.**

Y el caso que trajiste vos: **Multi-Shot pega 1.477 contra los 3.246 de Starfall** — menos de la mitad. Si
su animación es más rápida y pega a varios, su DPS real puede ser el mejor de la clase y acá se lee como el
peor. Lleva `SkillBaseMultiplier = 0,8 × SkillMultiplier`
([SkillsInitializer.cs:627](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/SkillsInitializer.cs:627)),
mientras Penetration lleva `SkillFinalMultiplier = 2,0 ×`. **Es el ejemplo de manual de por qué hace falta
el WP6.**

### Duel Master (Magic Gladiator)

`MinPhys = Fue/6 + Ene/12` · `MinWiz = Ene/9` — la Energía alimenta las dos vías
([ClassMagicGladiator.cs](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassMagicGladiator.cs))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| fuerza | 100 % Fuerza | 3.573 | Flame Strike |
| energía | 100 % Energía | 2.029 | Flame Strike |
| híbrida | 50/50 | 2.795 | Flame Strike |

La híbrida queda **entre** las dos puras, no arriba: repartir no compensa. La de energía es la peor de las
tres pese a alimentar los dos tipos de daño.

Skill principal: **Flame Strike** (alcance 3, área). Nota: Doppelganger Self Explosion aparece más alto en
la build de energía (3.149) pero es una skill de evento — propongo excluirla del test.

### Lord Emperor (Dark Lord)

`MinPhys = Fue/7 + Ene/14` · el Comando alimenta el cuervo, el bono del cetro y la tasa de ataque
([ClassDarkLord.cs](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkLord.cs))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| fuerza | 70 % Fue / 30 % Com | 4.201 | Earthshake |
| comando | 40 % Fue / 60 % Com | 3.900 | Earthshake |

Skill principal: **Earthshake** — alcance **10**, área, y pega más que cualquier skill de las otras clases
salvo el Rage Fighter y el Blade Master de energía. Alcance 10 es el doble que casi todo el resto: en tiempo
de muerte real esa ventaja no aparece en ninguna tabla de daño.

⚠️ **El cuervo no está medido.** Es una fuente de daño propia del Dark Lord que el harness ignora, así que
las dos filas subestiman la clase, y más la de comando.

### Dimension Master (Summoner)

`MinPhys = (Fue+Agi)/7` · Wizardry y Curse ambos desde Energía · `SkillMultiplier = 1` constante
([ClassSummoner.cs](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassSummoner.cs))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| energía | 100 % Energía | 1.487 | Lightning Shock |

**Sus skills de Curse pegan la mitad que las de Wizardry** (Explosion 793, Requiem 823, Pollution 837 contra
Lightning Shock 1.487) pese a salir del mismo stat. Es un desbalance interno de la clase, no entre clases.

### Fist Master (Rage Fighter)

`MinPhys = Fue/7 + Vit/15` · `SkillMultiplier = 0,5 + 0,001×Ene` · `VitalitySkillMultiplier = 0,5 + 0,001×Vit`
([ClassRageFighter.cs:85-100](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassRageFighter.cs:85))

| Arquetipo | Reparto | Daño/uso | Skill principal |
|---|---|---|---|
| fuerza | 100 % Fuerza | 6.361 | Killing Blow / Phoenix Shot |
| **vitalidad** | 100 % Vitalidad | **16.436** | Phoenix Shot |
| energía | 60 % Fue / 40 % Ene | 8.867 | Dragon Roar |

**Está roto y hay que decidir qué hacer antes de seguir midiendo.** Cinco de sus skills declaran
**4 impactos por uso** (Killing Blow, Chain Drive, Phoenix Shot, Dragon Roar) o 2 (Beast Uppercut), y todas
cobran `SkillFinalMultiplier = VitalitySkillMultiplier`
([FixSkillMultipliersPlugIn.cs:208-212](../../OpenMU/src/Persistence/Initialization/Updates/FixSkillMultipliersPlugIn.cs:208)).
Con 6.240 de Vitalidad ese multiplicador vale **6,74**; con 700 vale 1,2. El resultado: la build de
vitalidad **mata al Iron Wheel de un solo uso** (16.436 contra 17.000 de vida) y saca 362 % sobre la mediana.

Dato aparte: Dragon Slasher recibe un **×3 extra contra monstruos** por número de skill
([AttackableExtensions.cs:240](../../OpenMU/src/GameLogic/AttackableExtensions.cs:240)).

---

## Roster propuesto para el test in-game

Catorce personajes, nivel 400, 15 resets, 6.840 puntos, arma T5 común +13, sin armadura relevante.

| # | Clase | Arquetipo | Arma | Skill del test | Alcance | Área |
|---|---|---|---|---|---|---|
| 1 | Blade Master | fuerza | Dark Breaker | Strike of Destruction | 5 | sí |
| 2 | Blade Master | energía | Dark Breaker | Strike of Destruction | 5 | sí |
| 3 | Grand Master | energía | Platina Staff | Hellfire *(o Decay)* | 4 | sí |
| 4 | High Elf | arquería | Albatross Bow + Arrows | Starfall | 8 | no |
| 5 | High Elf | arquería | Albatross Bow + Arrows | **Multi-Shot** | 6 | sí |
| 6 | High Elf | melé | Elemental Mace | Starfall *(confirmar)* | 8 | no |
| 7 | Duel Master | fuerza | Rune Blade | Flame Strike | 3 | sí |
| 8 | Duel Master | energía | Rune Blade | Flame Strike | 3 | sí |
| 9 | Duel Master | híbrida | Rune Blade | Flame Strike | 3 | sí |
| 10 | Lord Emperor | fuerza | Shining Scepter | Earthshake | 10 | sí |
| 11 | Lord Emperor | comando | Shining Scepter | Earthshake | 10 | sí |
| 12 | Dimension Master | energía | Storm Blitz Stick | Lightning Shock | 6 | sí |
| 13 | Fist Master | fuerza | Piercing Blade Glove | Killing Blow | 2 | no |
| 14 | Fist Master | vitalidad | Piercing Blade Glove | Phoenix Shot | 4 | sí |

La fila 5 está a propósito: es el par Starfall / Multi-Shot con el **mismo personaje**, que es la manera de
aislar cuánto vale la velocidad de animación sin que cambie nada más. Si Multi-Shot empata o gana en tiempo
de muerte pegando la mitad, queda demostrado que el daño por golpe no sirve solo — y eso cambia cómo se
juzga a todas las clases.

---

## Principio de diseño: el daño se paga con riesgo

**Decidido.** El daño de una skill tiene que ser inversamente proporcional a lo cómodo que es usarla. Si
una skill obliga a acercarse, pega más; si deja pegar de lejos, pega menos. El mago con Cometfall (alcance
3) tiene que pegar más que con Decay (alcance 6), porque con Cometfall se está exponiendo.

**Hoy está al revés.** Medido a +13 con el Grand Master:

| Skill | Alcance | Daño/uso | Debería |
|---|---|---|---|
| Decay | 6 | 1.486 | el más bajo de los tres |
| Aqua Beam / Ice Storm | 6 | 1.463 / 1.456 | bajo |
| **Cometfall** *(su maestría se llama "Blast Strengthener")* | **3** | **1.442** | **el más alto** |
| Hellfire | 4 | 1.541 | medio |

Cometfall es la que más obliga a acercarse **y la que menos pega**. Decay es la más cómoda y pega más.

Esto convierte el alcance en el eje que ordena la tabla de skills, y da un criterio objetivo para el WP10
en vez de tocar números a ojo. Falta definir **cuánto** es "un poco menos" por casilla de alcance — un
5 %, un 10 % — y si el área y los impactos por uso entran en la misma cuenta (una skill de área que además
pega de lejos debería pagar dos veces).

Queda como decisión abierta el número exacto, no el principio.

**Cómo se cruza con los dos escenarios**: el alcance no se paga una sola vez. Una skill que pega de lejos
**y** en área cobra dos ventajas, así que debería pagar las dos — su daño por objetivo tiene que ser el
más bajo de la clase. La que obliga a pegarse al monstruo y solo alcanza a uno es la que más pega. Eso da
una escala con cuatro escalones en vez de dos:

| Perfil | Ejemplo | Daño por objetivo |
|---|---|---|
| cerca · un objetivo | Cometfall (alc 3) | el más alto |
| cerca · área | Flame Strike (alc 3, área) | alto |
| lejos · un objetivo | Starfall (alc 8) | medio |
| lejos · área | Earthshake (alc 10, área) | el más bajo |

Hoy Earthshake es de las que más pega del juego, o sea el escalón de abajo está arriba de todo.

## Decisiones abiertas

Ninguna de estas la puedo tomar yo. Cada una cambia qué se mide:

1. **¿La Elfa melé existe?** El código la permite. Si no va a existir, sale del test (y del juego).
2. **¿Mago: Hellfire o Decay?** 3,5 % de daño contra 50 % de alcance.
3. **¿Se acepta que la build de energía gane a la de fuerza pura en DK y RF?** Hoy pasa en las dos. Si la
   intención es que Fuerza sea la build de daño, el `0,001 × Energía` del `SkillMultiplier` es la palanca.
4. **¿Qué hacemos con el Rage Fighter?** Mata de un uso. Las opciones son bajar el
   `VitalitySkillMultiplier`, sacarle impactos a las skills, o declarar que la build de vitalidad no es
   viable. Es la corrección más grande que sale de la medición.
5. **¿Skills de evento dentro o fuera?** Doppelganger Self Explosion es la mejor del MG de energía.
6. **¿El cuervo del Dark Lord cuenta como daño de la clase?** Si cuenta, hay que medirlo aparte.
7. **¿Rendimiento relativo entre arquetipos de una misma clase?** ¿Todas las builds viables tienen que
   pegar igual, o la tanque pega menos a cambio de aguantar? Sin este número no hay contra qué comparar.

---

# Kit declarado: High Elf

**Decidido.** Primera clase con su kit cerrado. Sirve de molde para las demás.

## Regla de la escala

El porcentaje es sobre el **tiempo de matar**, no sobre el número de daño. Si la skill de referencia mata en
10 segundos, una del 70 % hace el 70 % del trabajo por segundo y tarda ~14. Eso quiere decir que el
contrato se cumple o se incumple en **DPS**, no en daño por golpe: una skill que pega la mitad al doble de
velocidad vale 100 %.

**Menos alcance = más daño.** La que obliga a acercarse es la referencia.

## Las tres skills

La Elfa se juega **siempre con arco**. La ruta melé existe en el código pero no es una build soportada.

| Skill | Alcance | Objetivo | Hoy | Qué hay que tocar |
|---|---|---|---|---|
| **Multi-Shot** | **3** | **100 %** *(referencia)* | alcance 6, y es la que **menos** pega de la clase | bajar alcance a 3 y subirla a ser la más fuerte |
| **Penetration** | 6 | 70 % | alcance 6 ✅ | ajustar daño al 70 % del DPS de Multi-Shot |
| **Ice Arrow** | 6 | 70 % + control | alcance **8** | bajar alcance a 6, ajustar al 70 %, y agregarle el control |

Es un vuelco: hoy Multi-Shot rinde 1.472 y Starfall 3.250, o sea que la más incómoda de usar es la que
menos pega. Con este kit se invierte.

## El control de Ice Arrow

- **Congelamiento de 3 segundos.**
- **No deja teletransportar al mago.**
- **Enfriamiento de 8 segundos** entre usos.

Estado de cada pieza en el código:

| Pieza | Estado | Detalle |
|---|---|---|
| Congelamiento | **existe** | `Stats.IsFrozen` — su descripción dice literalmente *"can't move because he is frozen (ice arrow)"* |
| Bloquear el teleport | **existe el mecanismo** | `WizardTeleportAction` ya tiene una lista de efectos que lo impiden (Stone, Stun, Sleep, Freeze2, Earth Binds). Alcanza con que Ice Arrow aplique uno de esos y esté en la lista |
| Enfriamiento de 8 s | **no existe** | `CreateSkill` tiene un parámetro `cooldownMinutes` que **está muerto**: se declara y no se usa en ningún lado. Y sería en minutos, no segundos |

⚠️ **El cooldown es un sistema nuevo, no un ajuste**: hace falta un tiempo por skill y por jugador,
chequeado antes de lanzarla, más el aviso al cliente para que dibuje el enfriamiento. Una vez hecho sirve
para todas las clases, pero es un paquete de trabajo aparte del balance.

## Pendiente en este kit

**Starfall y Triple Shot no están declaradas.** Hoy son parte del repertorio de la Elfa y Starfall es su
skill más fuerte (3.250, alcance 8). Hay que decidir si:

- se sacan del kit,
- quedan como skills de bajo porcentaje por su alcance largo (Starfall llega a 8, más que las tres
  declaradas), o
- Triple Shot queda como la de corto alcance junto a Multi-Shot — hoy pegada al monstruo pega 4.289 porque
  impacta 3 veces, y a distancia 1.441 porque impacta una sola.

## Kit final de la High Elf

| Skill | Alcance | Objetivo | Estado hoy | Qué hay que tocar |
|---|---|---|---|---|
| **Multi-Shot** | **3** | **100 %** *(referencia)* | alc 6 · 1.472 · la que menos pega | bajar alcance a 3 · subirla a la más fuerte |
| **Triple Shot** | 6 | 70 % | alc 6 · 4.289 pegado / 1.441 lejos | ajustar al 70 % · **conservar su patrón** |
| **Penetration** | 6 | 70 % | alc 6 · 3.093 | ajustar al 70 % |
| **Ice Arrow** | 6 | 70 % + control | alc 8 · 3.189 | bajar a 6 · ajustar al 70 % · agregar control |
| **Starfall** | — | **deshabilitada** | alc 8 · 3.250 · la más fuerte | sacarla del repertorio de la clase |

Starfall se saca porque es exactamente lo que el diseño no quiere: la de **mayor alcance** (8) y la que
**más pega**. Se implementa quitando a la Elfa de las clases habilitadas de esa skill.

## Patrón "premiar la cercanía" — extender a otras clases

**Decidido.** Triple Shot es el molde: **pegado al monstruo impacta 3 veces (4.289), de lejos impacta una
sola (1.441)**. La misma skill, el triple de rendimiento por acercarse. Eso es lo que se quiere replicar en
las clases que tengan skills de ese tipo.

Mecánicamente sale de `AreaSkillSettings`: `maximumHitsPerTarget` mayor que 1 más un
`hitChancePerDistanceMultiplier` menor que 1, o el conteo de proyectiles del cono.

### Quiénes ya lo tienen, y en qué estado

| Clase | Skill | Impactos cerca (d1) | Lejos | Veredicto |
|---|---|---|---|---|
| High Elf | Triple Shot | **2,93** | 0,98 (d3) | ✅ **el molde: premia acercarse** |
| Grand Master | Twister | 1,36 | 0,30 (d5) | ⚠️ castiga de más |
| Grand Master | Evil Spirit | 1,26 | 0,20 (d7) | ⚠️ castiga de más |
| Grand Master | Flame | 0,97 | **0,04** (d5) | ❌ roto: a 5 casillas hace 61 de daño |

La diferencia es de fondo: **Triple Shot premia acercarse; las tres del mago castigan alejarse.** Pegado al
monstruo Triple Shot da el triple, mientras Flame a distancia media directamente no existe. El patrón que
se quiere es el primero — un bono por cercanía, no una anulación por distancia.

Como el mago es además la clase que menos pega del juego, esas tres necesitan las dos correcciones: subir
su piso y suavizar la caída por distancia.

---

# Buffs: reglas del balance

**Decidido.**

## Regla 1 — la comparación se hace con los buffs propios

Por ahora, **todas las clases tienen que pegar lo mismo estando cada una con sus propios buffs puestos**.
No desnudas y no con los buffs de todo el grupo: cada personaje con lo que se puede dar a sí mismo.

⚠️ Todo lo medido hasta hoy en [`05-mediciones-offline.md`](05-mediciones-offline.md) y
[`07-mediciones-area.md`](07-mediciones-area.md) es **sin ningún buff**. Hay que rehacerlo con los buffs
propios aplicados antes de sacar conclusiones de clase.

## Regla 2 — después, con todos los buffs del grupo

Una segunda medición, aparte: **el grupo completo buffeado entre sí**. Es otro escenario y da otro
resultado — una clase puede estar pareja sola y desbocarse cuando la buffean. No se mezcla con la primera.

✅ **Hecho y es el escenario que manda para la Elfa.** Está definido de una vez para las siete clases en
[`09-buffs-de-party.md`](09-buffs-de-party.md): quién tira cada buff, con qué build, y cuánto da medido.
La medición sale en segundos, no en daño: [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md).

## Regla 3 — los buffs de la Elfa escalan con todos sus stats

**El problema a resolver**: hoy los buffs de la Elfa escalan con Energía, así que la build óptima para
buffear es la que no pega. Eso produce Elfas que existen solo para tirar buffs y no juegan.

**La regla**: los buffs de la Elfa escalan con **todos sus stats por igual** — Fuerza, Agilidad, Vitalidad
y Energía, las cuatro con el mismo peso. Una Elfa de arquería tiene que buffear igual de bien que una de
Energía, porque su presupuesto de puntos es el mismo.

**Contrapartida**: hay que **bajar la cantidad de buffs** para que el total siga siendo coherente. Si cada
buff escala con la suma de los cuatro stats en vez de con uno, el efecto agregado se dispara; se compensa
recortando el repertorio.

**Por qué la Vitalidad también cuenta**: si se excluyera, la build tanque volvería a ser la peor buffeadora
y se reintroduce el mismo problema por la puerta de atrás.

✅ **Hecho** en Heal, Greater Defense y Greater Damage (`ElfBuffScaling`, update 121). Lo que **no** se hizo
es la contrapartida: no se recortó ningún buff. La potencia sí se disparó — Greater Damage pasó de **+5** a
**+992** para una Elfa de arquería —, y esa diferencia se absorbió bajando el daño de las skills, no el
repertorio. Cuáles buffs se recortan sigue abierto.

## Regla 4 — Ice Arrow lleva enfriamiento

8 segundos entre usos. Es lo único del kit de la Elfa que necesita un sistema que no existe:
`CreateSkill` declara un parámetro `cooldownMinutes` que **nunca se usa**, y sería en minutos.

Hace falta: tiempo de enfriamiento por skill y por jugador, chequeo antes de lanzarla, y aviso al cliente
para que lo dibuje. Sirve para todas las clases una vez hecho.

✅ **Hecho**, servidor y cliente: [`08-sistema-de-enfriamiento.md`](08-sistema-de-enfriamiento.md).

## Buffs de la Elfa: estado y fórmula ✅ aplicada

Repertorio (5 skills de soporte). **Ninguna se recortó**; las tres que escalaban cambiaron de fórmula:

| Skill | Tipo | Escalaba con | Escala ahora con |
|---|---|---|---|
| Heal | regeneración | Energía | `(Fue + Agi + Vit + Ene) / 5` |
| Greater Defense | buff | Energía | `(Fue + Agi + Vit + Ene) / 8` |
| Greater Damage | buff | **Energía** — `3 + Ene/7` | `3 + (Fue + Agi + Vit + Ene) / 7` |
| Infinity Arrow | buff propio | — | — |
| Recovery | regeneración | — | — |

Antes, el bono de Greater Damage era **un punto de daño cada 7 de Energía**, y nada más: por eso la Elfa
óptima para buffear era la que no pega. Con la fórmula nueva, cualquier Elfa da **+992** a nivel 400 con 15
resets, porque la suma de sus cuatro stats es la misma sea cual sea el reparto.

### Fórmula propuesta

Reemplazar `Ene / 7` por **`(Fue + Agi + Vit + Ene) / 7`** — los cuatro stats con el mismo peso, mismo
divisor.

Qué consigue:

- **Una Elfa de arquería buffea exactamente igual que una de Energía.** Como el presupuesto de puntos es el
  mismo para todas, la suma de los cuatro stats es la misma, y el buff deja de depender de la build.
- **El techo no sube**: una Elfa que hoy pone todo en Energía llega al mismo valor que llegará cualquier
  Elfa mañana. Lo que cambia es que deja de ser la única que llega.
- **La Vitalidad cuenta**, así que la build tanque tampoco queda como mala buffeadora.

**Contrapartida a aplicar**: como ahora *todas* las Elfas llegan al techo en vez de solo una, la potencia
promedio de los buffs en el juego sube. Se compensa **recortando el repertorio** — de las 5 actuales a
menos. Cuáles se sacan queda por decidir.

Mismo tratamiento para Heal y Greater Defense, que escalan igual.
