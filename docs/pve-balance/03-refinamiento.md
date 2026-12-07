# 03 — Curva de refinamiento: armas, armaduras y excellent

> Cierra el **WP3** de `PLAN.md` y amplía su alcance: además de la curva de armas,
> define la de armaduras (que `00-reglas.md` había dejado fuera) y el rol de las excellent.
> La implementación es el **WP8**.

## Arquitectura: tres capas, y el arma es una regla, no una herramienta de balanceo

El principio que ordena todo el resto:

> **El escalado del arma es igual para todos, sin excepciones. Las clases que se salgan del eje se
> corrigen en la clase, nunca dándole más porcentaje a su arma.**

Si se usa el arma para compensar que una clase pega poco, la compensación queda enterrada en la capa
equivocada: se rompe apenas se toque la clase, no se puede explicar al jugador, y obliga a rehacer las
tablas de items cada vez que se ajusta un `SkillMultiplier`. Con la regla separada, la tabla de armas
es un contrato estable —"un +13 de T5 vale 34 % para cualquiera"— y el balanceo pasa a ser un
problema de siete números, no de doscientos ítems.

| Capa | Qué es | Cuándo se toca | Palancas |
|---|---|---|---|
| **1 · Items** | una regla uniforme | una vez | `WeaponRise` por tier, curva de refinamiento, excellent |
| **2 · Clases** | corrección de outliers | tras cada medición | `SkillMultiplier`, divisores stat→daño, `AttackRatePvm`, `AttackSpeed` |
| **3 · Contenido** | dificultad por fase | al abrir cada tope | `MonsterAttributeScaler` |

**Capa 1 (ahora): B′.** Todo el progreso de tier y de refinamiento vive en el porcentaje; las tablas
de daño plano no se tocan. Ver [Escalado a futuro](#escalado-a-futuro-fases-de-resets) para por qué el
porcentaje y no el plano, y
[las otras variantes](#la-alternativa-descartada-solo-daño-plano-proporcional-sin-atributo-nuevo)
(A, B, D, E, J) para por qué esta.

**Capa 2 (WP7 + WP9, después de medir).** Acá se corrigen las clases que se desvíen del eje.

**Capa 3 (en cada fase): el escalador.** Un número por fase. Ver
[checklist de fase](#checklist-de-fase).

### Por qué la separación es legítima y no un deseo

Porque el efecto del arma y el multiplicador de clase **se componen multiplicativamente y no
interfieren**. El daño final es
`((base + skill) × (1 + p) − defensa) × SkillMultiplier`: al comparar con arma contra sin arma, el
`SkillMultiplier` sale de los dos lados de la división y se cancela. Verificado con un arma de +50 %
contra un mob de 215 de defensa:

| Clase | `SkillMultiplier` | sin arma | con arma +50 % | efecto |
|---|---|---|---|---|
| RF débil | 0,5 | 192 | 342 | ×1,78 |
| Elfa | 1 | 565 | 955 | ×1,69 |
| DW | 1 | 620 | 1038 | ×1,67 |
| DK | 2 | 1460 | 2405 | ×1,65 |
| MG energía | 2 | 3170 | 4970 | ×1,57 |

**El mismo arma da el mismo aumento relativo a las cinco**, tengan multiplicador 0,5 o 2. La única
variación (1,57-1,78) viene de cuánto pesa la defensa del monstruo sobre el daño base de cada una, y
va a favor de las clases débiles — o sea que es benigna.

Eso es lo que habilita el orden: **primero la capa 1 para todos, después medir, después corregir
clases.** Y también obliga a ese orden: la capa 1 mueve la línea base de las siete clases a la vez,
así que ajustar clases antes es trabajo que se tira.

### Qué hace falta para que "salirse del eje" signifique algo

La capa 2 no es accionable hasta que el eje esté escrito como contrato medible. Mínimo:

- **Métrica**: daño medio por golpe contra el mob de referencia (Iron Wheel, def 215).
- **Condiciones fijas**: 15rr, arma y armadura T5 común +13, la skill principal de cada arquetipo.
- **Eje**: la mediana de las siete clases en esa medición.
- **Tolerancia**: ±10 % (de `00-reglas.md`).
- **Regla**: quien quede fuera de la banda se corrige con las palancas de clase, en el orden de
  impacto de WP9. El arma no se toca nunca para esto.

⚠️ **No adivinar quién se desvía.** Muchas skills tienen un `SkillFinalMultiplier` propio que
reemplaza al multiplicador de la clase
([FixSkillMultipliersPlugIn.cs:192-218](../../OpenMU/src/Persistence/Initialization/Updates/FixSkillMultipliersPlugIn.cs:192)):
el Ice Arrow de la Elfa cobra `2 × SkillMultiplier` y el Killing Blow del RF cobra
`VitalitySkillMultiplier`, así que el `0,5` del Rage Fighter o el `1` de la Elfa **no significan lo
que parecen**. La lista de outliers sale del harness del WP5, no de leer las constantes.

## Qué se busca

Tres objetivos, en este orden:

1. **Que el arma aporte el mismo porcentaje de daño a todas las clases.** Un +13 de un mismo tier
   tiene que valer lo mismo para una espada, un arco, un cetro y un staff.
2. **Que el refinamiento se sienta cada vez más, no cada vez menos.** Curva acelerada: el salto de
   +12 a +15 tiene que ser mucho mayor que el de +0 a +3.
3. **Que subir de tier y conseguir una excellent importe.** Hoy no importan casi nada, y en el caso
   de las excellent el efecto está literalmente invertido.

> ⚠️ **Alcance: esto es la capa 1 — arregla el eje del arma, no el balance de clases.** Todas las
> tablas de este documento miden *cuánto aporta el arma al daño base*. Que las clases queden parejas
> es la capa 2 y se resuelve en el **WP7/WP9** con el harness. Un arma pareja no implica clases
> parejas: hoy el DK aporta menos con su arma que el DW y puede terminar arriba igual por su
> `SkillMultiplier` de 2.

---

## Lo que está roto (verificado en código)

### 1. Hay cinco mecanismos distintos y uno de ellos está vacío

| Arma | Atributo | Dónde se aplica | Efecto real |
|---|---|---|---|
| Staff (DW/MG/SM) | `StaffRise` → `WizardryAttackDamageIncrease` ([ClassDarkWizard.cs:81](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkWizard.cs:81)) | multiplica **base + skill** | % completo |
| Libro (SM) | `BookRise` → `CurseAttackDamageIncrease` ([ClassSummoner.cs:120](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassSummoner.cs:120)) | multiplica **base + skill** | % completo |
| Cetro (DL) | `ScepterRise` → `RavenAttackDamageIncrease` ([ClassDarkLord.cs:83](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkLord.cs:83)) | **solo el cuervo** | el golpe del DL no recibe nada |
| Arco (Elf) | flechas → `PhysicalBaseDmgIncrease` ([ClassFairyElf.cs:81](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassFairyElf.cs:81)) | multiplica **solo la base** | +3/5/7 % y nada más |
| Espada / hacha / lanza / guante | — | — | **nada** |

### 2. El % físico y el % mágico no son la misma cosa

En [`GetBaseDmg`](../../OpenMU/src/GameLogic/AttackableExtensions.cs:820):

```csharp
case DamageType.Wizardry:
    minimumBaseDamage = (int)((attackerStats[Stats.MinimumWizBaseDmg] + skillMinimumDamage) * attackerStats[Stats.WizardryAttackDamageIncrease]);
case DamageType.Physical:
    minimumBaseDamage = (int)attackerStats[Stats.MinimumPhysBaseDmg] + skillMinimumDamage;   // sin multiplicador
```

El multiplicador físico que sí existe (`PhysicalBaseDmgIncrease`) está *dentro* de
`MinimumPhysBaseDmg` ([CharacterClassInitialization.cs:118](../../OpenMU/src/Persistence/Initialization/CharacterClasses/CharacterClassInitialization.cs:118)),
o sea que **multiplica la base pero no el daño de la skill**. En PVE se pega con skill: un 1 % melé
rinde menos que un 1 % mago aunque el número sea idéntico.

### 3. Una sola tabla plana para armas de potencia muy distinta

[Weapons.cs:41](../../OpenMU/src/Persistence/Initialization/VersionSeasonSix/Items/Weapons.cs:41) y
[ArmorInitializerBase.cs:20](../../OpenMU/src/Persistence/Initialization/Items/ArmorInitializerBase.cs:20)
usan **la misma tabla** `{0,3,6,…,49,57,66}` para todo:

- Un Kris (6-11 de daño) y una Beuroba (190-226) ganan **los dos +49 al +13**.
- Un Bronze Armor (14 def) y un Great Dragon Armor (75 def) ganan **los dos +49 al +13**.

Consecuencia medida a 15rr (base 850 físico / 740 mágico + 95 de skill):

| Aporte del arma al daño final, a +13 | T1 | T3 | T5 | T7 |
|---|---|---|---|---|
| Melé (Halberd → Beuroba) | 8 % | 14 % | 20 % | **27 %** |
| Arco (Elven → Sylph Wind) | 7 % | 12 % | 23 % | **25 %** |
| Staff (Angelic → Grand Viper) | **60 %** | 80 % | 110 % | **115 %** |

Dos lecturas: el mago aporta 4-7× más que el resto, **y** para el melé pasar del arma más básica a
la mejor del juego cambia el daño final un 19 % — el equipo no importa.

### 4. Las excellent dan al revés

Fórmula actual: `(minDmg × 25 / dropLevel) + 5`
([ItemPowerUpFactory.cs:360](../../OpenMU/src/GameLogic/ItemPowerUpFactory.cs:360)).

| Arma | daño base | exc. suma | multiplicador real |
|---|---|---|---|
| Kris (T1) | 6 | +30 | **×6,0** |
| Blade (T2) | 36 | +30 | ×1,83 |
| Heliacal Sword (T3) | 73 | +37 | ×1,51 |
| Dark Breaker (T5) | 128 | +35 | ×1,27 |
| Beuroba (T7) | 190 | +37 | **×1,19** |

Tu intuición de que la excellent vale "×3 de base" solo es cierta alrededor del T2. En el tope del
juego una excellent suma un 19 %.

### 5. El cliente duplica las tablas en C++

[ZzzInventory.cpp:1016-1075](../../MuMain/src/source/Engine/Object/ZzzInventory.cpp:1016) recalcula
por su cuenta el bonus de nivel de daño, de `MagicPower` y de defensa:

```cpp
DamageMin += (std::min<int>(9, Level) * 3);
switch (Level - 9) { case 6: DamageMin += 9; ... }   // la misma tabla, hardcodeada
```

**Si se cambian las tablas del servidor y no esto, todos los tooltips del cliente mienten.** No es
un detalle cosmético: es como el jugador decide qué arma usar.

---

## El modelo nuevo

### Cambio estructural A — un solo % físico, aplicado en el mismo lugar que el mágico

Atributo nuevo `Stats.PhysicalAttackDamageIncrease` (espejo exacto de `WizardryAttackDamageIncrease`,
valor base 1), aplicado en `GetBaseDmg`:

```csharp
case DamageType.Physical:
    minimumBaseDamage = (int)((attackerStats[Stats.MinimumPhysBaseDmg] + skillMinimumDamage) * attackerStats[Stats.PhysicalAttackDamageIncrease]);
```

**Por qué un atributo nuevo y no `PhysicalBaseDmgIncrease`**: ese ya lo usa el doble arma con
`ExponentiateByAttribute` y "ad-hoc AggregateTypes"
([CharacterClassInitialization.cs:195-205](../../OpenMU/src/Persistence/Initialization/CharacterClasses/CharacterClassInitialization.cs:195)).
Moverlo de lugar cambiaría el 110 % del doble arma para que también multiplique la skill — otro
cambio de balance encima, en DK/MG/RF.

Alimentan el atributo nuevo:

- espada / hacha / lanza / guante / arco: su propio `WeaponRise` (nuevo)
- cetro del DL: `ScepterRise`, **además** de seguir alimentando al cuervo
- flechas y virotes de la Elfa: se mueven acá desde `PhysicalBaseDmgIncrease`

Staff y libro no se tocan: ya funcionan así.

⚠️ El `WeaponRise` nuevo necesita las mismas relaciones de promediado que
`MinimumPhysBaseDmgByWeapon` para el doble arma (`0.5f` + `ExponentiateByAttribute`), o un DK con dos
armas cobra el % dos veces.

### Cambio estructural B — una tabla de rise por tier (y, solo para armaduras, tabla multiplicativa)

Para las armas **no hace falta tocar el motor**: el `WeaponRise` nuevo se declara igual que el
`StaffRise` de hoy —`BaseValue` = `R0` del ítem, `BonusPerLevelTable` = la tabla de su tier— y las
siete tablas son aditivas, como todas las que ya existen. Es exactamente el patrón que el código usa
para las variantes par/impar del staff.

El elemento multiplicativo hace falta **solo si se decide también hacer proporcional la defensa de
las armaduras** (paquete R5). Hoy `ItemLevelBonusTable` solo suma
(`CombinedElement.Value => e1.Value + e2.Value`,
[CombinedElement.cs:37](../../OpenMU/src/AttributeSystem/CombinedElement.cs:37)), que es por qué el
+13 suma +49 tanto al Bronze Armor como al Great Dragon. La solución es un elemento producto
(`ScaledElement`) más un flag `IsMultiplicative` en `ItemLevelBonusTable`, elegido en
[`GetBasePowerUpWrappers`](../../OpenMU/src/GameLogic/ItemPowerUpFactory.cs:203): así **una sola
tabla compartida** sirve para todas las piezas. La alternativa —una tabla por ítem— serían ~200
tablas en la DB.

### Cambio estructural C — la potencia base sale del tier, no del ítem suelto

`R0` (el % del arma a +0) se fija **por tier**, con la tabla de tiers que ya usa
[`referencia-armas.md`](referencia-armas.md). Dentro de un tier las armas se siguen diferenciando por
daño plano, velocidad y requisitos.

### La curva

`f(L) = (1,22^L − 1) / (1,22^15 − 1)`

| L | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| f(L) | 0 | ,012 | ,026 | ,044 | ,065 | ,091 | ,123 | ,161 | ,208 | ,266 | ,336 | ,422 | ,527 | ,654 | ,810 | 1,00 |

Sobre tu idea de "+1 de 1, +2 de 3, +3 de 7": eso es duplicar el incremento cada nivel, y a +15 da
32767. Lo que sí se puede sostener es **la forma**: cada nivel vale más que el anterior, con razón
1,22. Los incrementos van 1,2 · 1,4 · 1,8 · 2,1 · 2,6 · 3,2 · 3,8 · 4,7 · 5,8 · 7,0 · 8,6 · 10,5 ·
12,7 · 15,6 · 19,0 (en % del total). El último nivel vale **16 veces** el primero; hoy vale 3.

---

## Números propuestos

### Regla de oro: **todo el progreso va al % , el daño plano no se toca**

Esta es la decisión que hace que el modelo aguante el futuro, y está justificada abajo en
[Escalado a futuro](#escalado-a-futuro-fases-de-resets). En una frase: el daño plano se diluye a
medida que suben los stats y el % no. Si el progreso de tier y de refinamiento vive en el % , el
balance se sostiene solo cuando subas el tope a 30 o 50 resets.

Consecuencias prácticas, todas buenas:

- Las tablas `DamageIncreaseByLevel` y `DefenseIncreaseByLevel` **quedan como están**.
- Por lo tanto **el cliente no se rompe**: `ZzzInventory.cpp` sigue calculando bien lo que muestra.
- Y no hace falta el elemento multiplicativo (**R2**) para las armas.

### % del arma por tier y nivel

`% del arma (L) = R0 × (1 + 1,5 × f(L))` — a +15 el arma multiplica por 2,5 su % de partida.

| Tier | R0 físico | +9 | +13 | +15 | R0 mágico | +9 | +13 | +15 |
|---|---|---|---|---|---|---|---|---|
| T1 | 8 | 11,2 | 15,9 | 20,0 | 13 | 18,2 | 25,8 | 32,5 |
| T2 | 10 | 14,0 | 19,8 | 25,0 | 17 | 23,8 | 33,7 | 42,5 |
| T3 | 12 | 16,8 | 23,8 | 30,0 | 21 | 29,4 | 41,6 | 52,5 |
| T4 | 14 | 19,6 | 27,7 | 35,0 | 25 | 35,0 | 49,5 | 62,5 |
| T5 | 17 | 23,8 | 33,7 | 42,5 | 30 | 42,0 | 59,4 | 75,0 |
| T6 | 19 | 26,6 | 37,6 | 47,5 | 37 | 51,8 | 73,3 | 92,5 |
| T7 | 25 | 35,0 | 49,5 | 62,5 | 45 | 63,0 | 89,2 | 112,5 |

Los R0 físicos son más bajos porque el arma física **además** aporta su daño plano; los mágicos son
el aporte completo. Los dos están calibrados contra el mismo objetivo.

**El `R0` mágico reemplaza al `magicPower` de cada ítem, no lo escala.** Es la decisión que evita
tocar `Item.bmd`: el `magicPower` del cliente queda como la bandera de "esto es un arma mágica" y
nada más, y las dos partes derivan el porcentaje del **tier**, que el cliente ya sabe calcular con
`GetDropLevel`. El costo es que dentro de un tier todos los staffs dan el mismo porcentaje; se
diferencian por velocidad, requisitos y daño plano. Es la misma simplificación que ya se aceptó del
lado físico.

### Resultado: aporte del arma al daño final a 15rr

| Tier | físico hoy +9 | **nuevo +9** | físico hoy +13 | **nuevo +13** | físico hoy +15 | **nuevo +15** |
|---|---|---|---|---|---|---|
| T1 | 6 % | 18 % | 8 % | 26 % | 10 % | 32 % |
| T2 | 9 % | 24 % | 11 % | 33 % | 13 % | 41 % |
| T3 | 12 % | 31 % | 14 % | 41 % | 16 % | 51 % |
| T4 | 15 % | 38 % | 17 % | 50 % | 19 % | 61 % |
| T5 | 18 % | 46 % | 20 % | 60 % | 22 % | 74 % |
| T6 | 24 % | 57 % | 26 % | 74 % | 28 % | 89 % |
| T7 | 25 % | 69 % | 27 % | 90 % | 29 % | 110 % |

Las armas mágicas del mismo tier aterrizan en los mismos números por construcción (T7 +13: 90 % el
melé, 91 % el staff). Las tres cosas que buscábamos quedan cumplidas: dentro de un tier las clases
dan lo mismo, el T7 vale **3,5 veces** el T1 (hoy vale 1,9 para el mago), y la curva acelera de
verdad — 69 → 90 → 110 contra el 25 → 27 → 29 de hoy.

**El precio, dicho claro**: el melé y el arco suben mucho, y el mago baja. En números de multiplicador
de daño base a +13: melé T7 pasa de ×1,27 a ×1,90 (**+50 %**) y el mago T7 de ×2,15 a ×1,91
(**−11 %**); en T1 el mago pasa de ×1,60 a ×1,26 (**−21 %**). Es la mezcla que recomendaba `PLAN.md`:
la línea base global se mueve poco, pero **las zonas altas van a quedar más fáciles para los físicos**
y hay que decidir si se re-tunea la vida de los monstruos de Tarkan para arriba o se acepta.

---

## Escalado a futuro: fases de resets

El servidor va a subir el tope de resets por fases (15 → 30 → …). Eso convierte la elección del
modelo en una decisión de **mantenimiento**, no solo de balance de hoy.

**El principio**: el daño plano se diluye cuando suben los stats; el porcentaje no. Un +49 de arma
vale un 5 % a 15rr y un 1 % a 100rr. Un +50 % vale un 50 % siempre.

Medido — ventaja del físico sobre el mago con la misma arma T7 +13, a medida que sube el tope:

| variante | 15rr | 30rr | 50rr | 100rr | deriva total |
|---|---|---|---|---|---|
| **hoy** | −33 % | −38 % | −41 % | −43 % | −10 pts *(y ya empieza roto)* |
| A — copia la curva del mago | +13 % | +5 % | 0 % | −4 % | −17 pts |
| B — plano proporcional | +13 % | +2 % | −4 % | −9 % | −22 pts |
| **B′ — todo el progreso en el %** | +13 % | +5 % | 0 % | −4 % | **−17 pts** |
| D — todos suben | +22 % | +10 % | +4 % | −2 % | −24 pts |

Dos lecturas:

1. **Sin tocar nada el problema empeora solo**: la brecha va de −33 % a −43 % a medida que agregás
   fases. No es un estado estable.
2. **B′ es tan estable como A** y encima cumple los otros dos objetivos. Hacer el plano proporcional
   (B) es lo que introduce deriva extra, porque le devuelve peso a un término que se diluye. Por eso
   la regla es dejar el plano quieto.

Y lo más importante para vos: **el equipo sigue importando a la larga.** Aporte del arma T7 +13 al
daño final según el tope:

| tope | hoy | con B′ |
|---|---|---|
| 15rr | 27 % | 91 % |
| 30rr | 17 % | 75 % |
| 50rr | 11 % | 67 % |
| 100rr | 6 % | **59 %** |

Hoy, a 50 resets, conseguir la mejor arma del juego te cambiaría el daño un 11 %. Con B′, un 67 %.

### Cómo calibrar para que dure

Calibrá el objetivo **en el medio del rango que pensás abrir**, no en el tope actual. Si el plan es
llegar a 30rr, calibrar a ~22rr deja la deriva simétrica (±7 %) en vez de gastarla toda para un lado.

### Lo que va a seguir necesitando mantenimiento

El % arregla el arma y la armadura, pero hay tres términos planos más en la fórmula que se van a
diluir con cada fase nueva:

- **`AttackDamage` de las skills** — es un valor plano; a 30rr una skill de 95 aporta la mitad que hoy.
- **Defensa de los monstruos** — se resta plana
  ([AttackableExtensions.cs:137](../../OpenMU/src/GameLogic/AttackableExtensions.cs:137)); a 30rr ya
  es ruido.
- **Vida de los monstruos** — si el daño escala lineal con los stats, cada fase la deja proporcional-
  mente más baja.

O sea que **cada fase nueva de resets va a pedir una pasada de vida/defensa de monstruos** aunque el
sistema de items quede perfecto.

### La herramienta para eso ya existe

[`MonsterAttributeScaler`](../../OpenMU/src/GameLogic/PlugIns/MonsterAttributeScaler.cs) es un feature
plug-in que multiplica vida, daño, defensa, tasa de ataque y tasa de defensa de todos los monstruos,
con porcentajes configurables por separado
([MonsterAttributeScalerConfiguration.cs](../../OpenMU/src/GameLogic/PlugIns/MonsterAttributeScalerConfiguration.cs)).
Hoy está desactivado. **Es exactamente la palanca de fase**: un número por fase, sin tocar ninguna
fórmula ni ningún dato de monstruo.

Con el daño creciendo lineal con los stats, los valores para mantener constante el tiempo de muerte:

| Fase | daño del jugador vs 15rr | `HealthPercentage` / `DefensePercentage` a poner |
|---|---|---|
| 15rr *(línea base)* | ×1,00 | 0 % |
| 20rr | ×1,16 | 16 % |
| 25rr | ×1,31 | 31 % |
| 30rr | ×1,47 | **47 %** |
| 50rr | ×2,09 | 109 % |
| 75rr | ×2,86 | 186 % |
| 100rr | ×3,64 | 264 % |

**Dos advertencias sobre usarlo tal cual:**

1. **`ScaleAllPercentage` sube también el daño de los monstruos.** Si le ponés 47 % a todo, los mobs
   pegan 47 % más fuerte y no era eso lo que hacía falta. Usá los campos individuales:
   `HealthPercentage` y `DefensePercentage` sí, `DamagePercentage` bastante menos.
2. **Es global: escala todos los monstruos de todos los mapas.** Al abrir 30rr, Lorencia también se
   endurece y el jugador nuevo lo paga. La solución es chica —un umbral de nivel de monstruo en el
   plug-in, para que solo escale de nivel N para arriba— y está en el paquete **R11**.

### Checklist de fase

Para repetir cada vez que se abre un tope nuevo, en este orden:

1. Correr el harness del WP5 con el presupuesto de puntos de la fase nueva.
2. Ajustar `HealthPercentage` / `DefensePercentage` del scaler al valor de la tabla de arriba.
3. Verificar que ningún arquetipo caiga en el acantilado `Overrates` (×0,3 cuando el
   `DefenseRatePvm` del mob supera el `AttackRatePvm` del jugador,
   [AttackableExtensions.cs:205](../../OpenMU/src/GameLogic/AttackableExtensions.cs:205)) — subir
   `DefenseRatePercentage` lo dispara.
4. Revisar `AttackDamage` de las skills principales: si el aporte de la skill cayó por debajo del
   ~5 % del golpe, subirlo.
5. Confirmar que el aporte del arma T7 sigue por encima del 50 % (tabla de la sección anterior).

## La alternativa descartada: solo daño plano proporcional, sin atributo nuevo

Es la opción más barata en código —no toca la fórmula de daño— y por eso hay que decir por qué no
alcanza. **El plano no escala con los stats y el % del mago sí.** Cualquier número plano que iguale en
un punto de la curva desiguala en todos los demás.

Para empatarle al mago a 15rr, la Beuroba +13 tendría que dar **+847 de daño plano** (hoy da 257).
Con ese número, a lo largo de la progresión:

| resets | ventaja del DK sobre el DW, hoy | con plano (+847) | con el modelo % |
|---|---|---|---|
| 0 | −14 % | **+85 %** | +10 % |
| 3 | −21 % | +58 % | +4 % |
| 6 | −26 % | +40 % | +1 % |
| 9 | −29 % | +28 % | −2 % |
| 12 | −31 % | +19 % | −4 % |
| 15 | −33 % | +12 % | −5 % |

El plano no arregla el desbalance: lo da vuelta y lo deja igual de grande, ahora a favor del melé
durante todo el camino hasta 15rr. El modelo con % se mantiene en una banda de ±10 % en toda la curva,
que es lo que pedía `00-reglas.md`.

**Y además no ahorra tanto trabajo como parece.** Hacer el plano proporcional al daño del arma exige
igual el elemento multiplicativo del **R2** (`CombinedElement` solo suma), y cambiar cualquier tabla
exige igual el espejo en el cliente del **R8**. Lo único que se ahorra es el R3, que son ~40 líneas:
un atributo en `Stats.cs`, dos líneas en `GetBaseDmg`, una relación y un valor base por clase, y el
promediado del doble arma.

> Si en algún momento se quiere el mínimo absoluto de código: **tablas aditivas por tier** (siete
> tablas en vez de una) da la curva exponencial y hace que el tier importe, con **cero cambios de
> motor** — ni R2 ni R3. Lo que no da es la paridad entre clases, que es justamente el problema
> original.

### Las otras variantes evaluadas

Aporte del arma al daño final a +13, y el cambio de poder que implica cada paquete:

| tier | melé hoy | mago hoy | **A** copia al mago | **B / B′** | **D** todos suben |
|---|---|---|---|---|---|
| T1 | 8 % | 60 % | 60 % | 26 % | 60 % |
| T4 | 17 % | 97 % | 97 % | 50 % | 112 % |
| T7 | 27 % | 115 % | 115 % | 91 % | 208 % |
| **spread T1→T7** | ×3,25 | ×1,92 | ×1,92 | **×3,50** | ×3,46 |
| físico T1 / T7 | — | — | +48 % / +69 % | **+16 % / +50 %** | +48 % / +142 % |
| mago T1 / T7 | — | — | 0 % / 0 % | **−21 % / −11 %** | 0 % / +43 % |

**A — "no tocar al mago"** es tentadora y más barata (el arma física copia la tabla aditiva del
staff; ni siquiera hace falta el R3 en su forma completa). Se descartó porque **la curva del mago
*es* la curva plana**: su spread T1→T7 es ×1,92 y su tabla de refinamiento es casi lineal. Copiarla
da paridad pero renuncia a los objetivos 2 y 3 — de hecho *empeora* el peso del tier para el melé,
que hoy tiene ×3,25. Además infla el daño físico un 48-69 % sin dar nada a cambio en progresión.

**D — "que suba todo"** no nerfea a nadie y cumple los tres objetivos, pero infla el mago tope un
43 % y el físico tope un 142 %. Es una opción válida si en algún momento se quiere un rebalanceo
general de monstruos; hoy obligaría a re-tunear todas las zonas altas antes de poder jugarlo.

### E — curva de stats sublineal (evaluada y descartada, con datos)

La idea: que el daño crezca **más lento que los stats**, con `daño = k × Fuerza^p` y `p < 1`. Es la
respuesta de manual al problema de las fases, y **se puede expresar con el motor tal como está**:
`InputOperator.Exponentiate` ya existe y está implementado con `Math.Pow`
([AttributeRelationshipElement.cs:74](../../OpenMU/src/AttributeSystem/AttributeRelationshipElement.cs:74)),
así que sale con dos relaciones y un atributo temporal, sin tocar C#.

Medido, **no paga**. Con el sistema de items ya porcentual, bajar de `p = 1,0` a `p = 0,75`:

| | p=1,00 | p=0,90 | p=0,85 | p=0,75 |
|---|---|---|---|---|
| aporte del arma T7 a 100rr | 59 % | 61 % | 62 % | **64 %** |
| suba de vida de monstruos, 15rr→30rr | +66 % | +58 % | +54 % | **+46 %** |
| daño a 0 resets (hoy 234) | 234 | 260 | 275 | **306** |

Cinco puntos de relevancia del arma y veinte de mantenimiento, a cambio de **distorsionar el early
game un 30 %** y de tocar la fórmula de daño de las siete clases a la vez. Descartada: el trabajo
está mejor puesto en el escalador de monstruos, que da lo mismo con un solo número.

### J — el arma como porcentaje puro, sin daño plano

El final lógico de B′: sacar el daño plano de las armas y que su aporte sea 100 % porcentual. Es el
modelo más limpio y el que nunca se diluye. No hace falta hacerlo: **B′ converge solo a J** a medida
que suben las fases, porque el plano pierde peso por sí mismo (91 % → 59 % del aporte a 100rr, y de
eso cada vez más viene del %). Hacerlo explícito rompería el early game, donde el plano del arma es
casi todo el daño del personaje. Queda anotado como el destino natural del sistema, no como tarea.

## Armaduras

No hay desbalance entre clases —todas usan `DefenseBase`—, así que acá solo aplican los objetivos 2
y 3. Pero hay un problema de escalado **peor que el de las armas**: la defensa se **resta** del daño
([AttackableExtensions.cs:137](../../OpenMU/src/GameLogic/AttackableExtensions.cs:137)), así que
frente a un daño que crece con los stats, cualquier defensa plana tiende a cero. Con 30 o 50 resets,
**subirle defensa plana a las armaduras no las salva: solo retrasa el momento en que dejan de
importar.**

Por eso la armadura necesita las dos piezas:

**1. Defensa plana proporcional al tier** (resuelve hoy). Misma regla que las armas, con el piso de
la tabla actual: `defensa(L) = base + max(tabla actual, base × 2 × f(L))`

| Pieza | def base | hoy +9 | **nuevo +9** | hoy +13 | **nuevo +13** | hoy +15 | **nuevo +15** |
|---|---|---|---|---|---|---|---|
| Bronze Armor (T1) | 14 | 41 | 41 | 63 | 63 | 80 | 80 ← *sin cambios* |
| Dragon Armor (T3) | 37 | 64 | 64 | 86 | 86 | 103 | **111** |
| Storm Crow Armor (T4) | 44 | 71 | 71 | 93 | **102** | 110 | **132** |
| Great Dragon Armor (T6) | 75 | 102 | **115** | 124 | **173** | 141 | **225** |
| Phoenix Soul Armor (T7) | 78 | 105 | **120** | 127 | **180** | 144 | **234** |

⚠️ Esto **sí** necesita el R2 y **sí** toca el cliente, porque cambia
`DefenseIncreaseByLevel`. Si se quiere el mismo ahorro que en las armas, se deja la tabla quieta y
todo el progreso va a la pieza 2.

**2. Reducción porcentual de daño** (resuelve el futuro). `Stats.ArmorDamageDecrease` ya existe y ya
está cableado como porcentaje sobre el daño final
([AttackableExtensions.cs:210](../../OpenMU/src/GameLogic/AttackableExtensions.cs:210)); hoy solo lo
usan la opción excellent 4 (`+4 %`), harmony y sockets. Darle a cada pieza un pequeño % que escale
con tier y refinamiento —igual que el `WeaponRise` de las armas— es lo que mantiene la armadura
relevante para siempre. **Con techo**: cinco piezas × un % cada una se apila rápido; conviene un
`MaximumValue` del orden de 0,50 para que nunca supere el 50 % de reducción.

**Cuidado con el orden de operaciones**: la defensa se resta antes del multiplicador de skill
([:137](../../OpenMU/src/GameLogic/AttackableExtensions.cs:137) contra
[:247](../../OpenMU/src/GameLogic/AttackableExtensions.cs:247)), así que cada punto vale ×2 contra un
DK y ×0,5 contra un RF. Un set Great Dragon +15 completo pasa de 705 a 1125 de `DefenseBase` → de 352
a 562 de `DefenseFinal` (la mitad, por
[CharacterClassInitialization.cs:103](../../OpenMU/src/Persistence/Initialization/CharacterClasses/CharacterClassInitialization.cs:103)).
**Eso se siente sobre todo en PVP**, y es el punto que más conviene medir antes de dar por buena la
constante 2.

Escudos: `ShieldDefenseIncreaseByLevel` es `{0,1,2,…,15}`, o sea 1 por nivel para todos
([ArmorInitializerBase.cs:21](../../OpenMU/src/Persistence/Initialization/Items/ArmorInitializerBase.cs:21)).
Mismo tratamiento, misma regla.

---

## Excellent

Hay que arreglar dos cosas: que hoy el efecto está invertido (×6 en T1, ×1,2 en T7), y que la
excellent tiene que **escalar más que la común**, no solo partir más arriba.

Propuesta: reemplazar `(minDmg × 25 / dropLevel) + 5` por un multiplicador que **crece con el
refinamiento**:

```
E(L) = 1 + 0,25 + Ek × f(L)          con Ek = 0,5
```

o sea ×1,25 a +0 y ×1,75 a +15, aplicado tanto al daño/defensa base como al `R0` del arma. Se calcula
en `CreateExcellentAndAncientBasePowerUpWrappers`, que ya recibe `item.Level`; no hacen falta tablas
nuevas porque excellent es una opción de la instancia, no de la definición.

| Beuroba T7 | común | excellent | la exc vale |
|---|---|---|---|
| +0 | 46 % | 59 % | ×1,09 |
| +9 | 64 % | 92 % | ×1,17 |
| +13 | 90 % | **156 %** | ×1,34 |
| +15 | 116 % | **232 %** | ×1,54 |

Es el efecto que buscás: a +0 una excellent apenas se distingue, pero **cada nivel de refinamiento
rinde mucho más en una excellent que en una común**, y a +15 aporta el doble. Refinar una excellent
pasa a ser la inversión obvia del endgame.

**`Ek` es la perilla exacta de "que escalen más"**: con 0,5 la exc +15 aporta 232 %; con 0,75, 276 %;
con 1,0, 323 % (el arma cuadruplica el daño del personaje). Recomiendo arrancar en **0,5** y subirla
después de medir — en las tres variantes el techo de 2,5 sobre `PhysicalAttackDamageIncrease` aguanta,
porque la mayor parte del salto viene del daño plano, no del % .

Ancient sigue la misma lógica, encima de la excellent.

---

## Techo

Todo esto se apila: tier × refinamiento × excellent × ancient × socket × harmony × opciones excellent
aleatorias (`+2 %` cada una) × alas. Sin techo, explota.

`AttributeDefinition.MaximumValue` ya existe y `ComposableAttribute` lo respeta
([ComposableAttribute.cs:82](../../OpenMU/src/AttributeSystem/ComposableAttribute.cs:82)), así que el
techo se pone declarativamente:

- `PhysicalAttackDamageIncrease` ≤ **2,5** (+150 %)
- `WizardryAttackDamageIncrease` ≤ **2,5**
- `CurseAttackDamageIncrease` ≤ **2,5**

Con la tabla propuesta un T7 +15 excellent llega a ~1,94; queda margen para socket y alas antes de
tocar el techo.

---

## Plan de implementación

Va **antes** del WP9 (ajuste por clase): mueve la línea base de todos, y ajustar clases sobre una base
que va a cambiar es trabajo perdido.

Ordenado para que **lo que arregla el desbalance entre clases salga primero y aislado**: R1-R4 y R7
ya dan la paridad, el tier y la curva exponencial, sin tocar el cliente y sin el R2. El resto es
opcional y se puede hacer después.

| # | Paquete | Qué toca | Depende de |
|---|---|---|---|
| **R1** | Medición previa | correr el harness del WP5 y guardar la foto de "antes" | WP5 |
| **R3** | Motor: % físico unificado | `Stats.PhysicalAttackDamageIncrease` (nuevo), `AttackableExtensions.GetBaseDmg`, las 7 `Class*.cs`, promediado de doble arma, `MaximumValue` | — |
| **R4** | Datos: armas | `Weapons.cs` — tablas de rise por tier, `WeaponRise` en `CreateWeapon`, `magicPower` recalibrado, cetro del DL, munición de la Elfa | R3 |
| **R6** | Excellent | `ItemPowerUpFactory.CreateExcellentAndAncientBasePowerUpWrappers` | R4 |
| **R7** | Update plug-in | espejo de R4/R6 + entrada nueva en `UpdateVersion.cs` | R4, R6 |
| **R10** | Medición posterior | harness otra vez + comparar contra R1 | R7 |
| — | *— corte: lo de arriba ya resuelve el desbalance —* | | |
| **R2** | Motor: elemento multiplicativo | `AttributeSystem/ScaledElement.cs` (nuevo), `ItemLevelBonusTable.IsMultiplicative`, `ItemPowerUpFactory.GetBasePowerUpWrappers` | — |
| **R5** | Datos: armaduras y escudos | `ArmorInitializerBase.cs` + `ArmorDamageDecrease` por pieza | R2, R3 |
| **R8** ✅ | Cliente | `ZzzInventory.cpp`, `ZzzInfomation.cpp`, `NewUICharacterInfoWindow.cpp` → `GameLogic/Items/ItemRiseStats.{h,cpp}` | R4, R5 |
| **R9** | Wiki | `docs/wiki/` (`index.html` + `js/`) + regenerar `referencia-armas.md` | R4-R6 |
| **R11** | Escalador de fase | `MonsterAttributeScalerConfiguration` + umbral de nivel de monstruo en `MonsterAttributeScaler` | — |

**R11** es el paquete de mantenimiento a futuro y es independiente de todo lo demás: se puede hacer
cuando se vaya a abrir la primera fase nueva. Lo único que agrega al plug-in existente es un
`MinimumMonsterLevel` en la configuración y un `if` en `ObjectAddedToMap`, para que subir el
escalador al abrir 30rr no endurezca Lorencia.

El **R8** aparece abajo del corte por una razón concreta: con la regla de dejar el daño plano quieto,
las tablas que el cliente tiene hardcodeadas **siguen siendo correctas**. Lo único que le falta al
cliente es *mostrar* el % nuevo del arma, que es una mejora de display, no una corrección. Pasa a ser
obligatorio recién cuando se toque `magicPower` (R4) o la defensa de armaduras (R5).

### Notas por paquete

**R2** — `CombinedElement` exige que los dos elementos tengan el mismo `AggregateType` y suma sus
valores. El elemento nuevo tiene que devolver `base × factor` manteniendo el `AggregateType` del
`BaseValueElement`, y propagar `ValueChanged` igual que hoy.

**R3** — el gotcha real es el doble arma. `PhysicalBaseDmgIncrease` tiene tres relaciones distintas
con `HasDoubleWield`; el atributo nuevo necesita su propio promediado o el DK con dos armas cobra dos
veces.

**R7** — ⚠️ `Persistence/Initialization/` **solo se aplica a una DB nueva**. Sin el plug-in, un
servidor ya existente no ve nada de esto. Implementado como
[`AddWeaponRiseUpdatePlugIn`](../../OpenMU/src/Persistence/Initialization/Updates/AddWeaponRiseUpdatePlugIn.cs),
`UpdateVersion.AddWeaponRise = 108`, mandatorio e idempotente.

**R8** — resultó obligatorio, no opcional: el cliente calcula el rise mágico por su cuenta, así que
al mover el mago a la curva por tier el tooltip habría mentido. Implementado como
[`ItemRiseStats.{h,cpp}`](../../MuMain/src/source/GameLogic/Items/ItemRiseStats.h) con las mismas
tablas, y `CalcMagicPower` / el bucle de ayuda del inventario pasan a usarlo.

**R8 · cierre.** El rise de las armas físicas ya se muestra, en las tres pantallas:

| Pantalla | Qué muestra | Dónde |
|---|---|---|
| Tooltip del item | `Aumento de daño del arma 8,3 %` | [ZzzInventory.cpp](../../MuMain/src/source/Engine/Object/ZzzInventory.cpp:5203) |
| Panel de personaje | `107 – 111 + 9`, el rango intacto y el rise al lado | [NewUICharacterInfoWindow.cpp](../../MuMain/src/source/UI/NewUI/Character/NewUICharacterInfoWindow.cpp:2895) |
| Tabla de ayuda | columna `Aumento`, nivel por nivel | [NewUIItemExplanationWindow.cpp](../../MuMain/src/source/UI/NewUI/Inventory/NewUIItemExplanationWindow.cpp:329) |

⚠️ **El bonus de excellent escala el valor del tier, no el ya refinado**, y alcanza a los ancient
igual que a los excellent
([ItemPowerUpFactory.cs:390](../../OpenMU/src/GameLogic/ItemPowerUpFactory.cs:390)). El cliente lo
hacía mal en el lado mágico: escalaba el refinado, que aplica la curva dos veces —un staff T5 +13
excellent anunciaba 93 % contra el 77 % real— y además ignoraba ancient. Corregido con
`GetWeaponRiseTotal` / `GetMagicRiseTotal`, que es el único lugar donde vive esa regla; hay un test
que la fija para las dos. Si aparece un tercer tipo de rise, tiene que pasar por ahí.

No repetir la tabla a mano en C++. Ya existe el precedente correcto:
[`GameLogic/Items/ShotgunStats.cpp`](../../MuMain/src/source/GameLogic/Items/ShotgunStats.cpp) es una
fórmula compartida que `ZzzInventory` llama en vez de calcular. Mismo patrón: un
`ItemLevelStats.{h,cpp}` con la curva, y los tres call sites pasan a usarlo
([ZzzInventory.cpp:1009](../../MuMain/src/source/Engine/Object/ZzzInventory.cpp:1009),
[:4066](../../MuMain/src/source/Engine/Object/ZzzInventory.cpp:4066),
[ZzzInfomation.cpp:598](../../MuMain/src/source/Engine/Object/ZzzInfomation.cpp:598)).

**R9** — la wiki tiene las tablas copiadas como constantes JS (`T_DUR`, y las de daño/defensa) y una
muestra de ítems con sus valores. Hay que actualizar las constantes, agregar la columna de % del arma
en la ficha de ítem, y regenerar `referencia-armas.md` con `Gen-WeaponTable.ps1` (que también hay que
adaptar, porque hoy solo lee las tablas planas).

---

## Riesgos y decisiones que quedan abiertas

1. **El PVP se mueve solo.** La fórmula de daño es la misma; solo `AttackRatePvp`, `DefenseRatePvp`,
   `DefensePvp` y el escudo SD son propios del PVP. El cambio de armaduras es el más sensible acá.
2. **Las zonas altas quedan más fáciles para los físicos.** +50 % de daño en T7 sin tocar la vida de
   los monstruos. O se acepta, o se re-tunean las zonas de Tarkan para arriba (fuera de este
   documento).
3. **Los magos de tier bajo pierden ~20 %.** Es el efecto buscado —un Angelic Staff +13 dando +60 %
   es justamente por qué el equipo no importa— pero se va a notar como nerf.
4. **Las armas Archangel están deliberadamente fuera de escala** (220-230 de daño base con drop level
   86). Con un modelo proporcional se disparan. Hay que decidir si se les fija el `R0` a mano o se las
   excluye del % .
5. **Las armas con socket tienen daño base más bajo a propósito** — su `R0` derivado del tier sería
   correcto, pero conviene verificar que no queden dobles al sumarles las seeds.
6. **Las constantes son de partida, no finales**: `1,22` (forma de la curva), `1,5` (cuánto multiplica
   el refinamiento), `2` (armaduras), `0,25` (piso de la excellent) y `Ek = 0,5` (cuánto escala la
   excellent con el refinamiento). El harness del WP5 es lo que las valida; ninguna se cierra sin
   medición.
