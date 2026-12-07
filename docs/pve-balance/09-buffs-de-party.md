# 09 — Los buffs de party: el escenario en el que se mide el balance

> **Este es el escenario compartido por las siete clases.** Cuando se balancee la próxima clase, se usan
> exactamente estos buffs, tirados por los mismos personajes, sin volver a discutirlos.
>
> Es la **Regla 2** de [`01-builds-y-skills.md`](01-builds-y-skills.md): el grupo completo buffeado entre sí.
> Los números medidos con este escenario están en [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md).

## La regla

El personaje que se mide está **en party con una de cada clase**, y todas le tiran lo que le pueden tirar.

- Cada buffeador es **nivel 400, 15 resets, 6.840 puntos** — las mismas condiciones que el personaje medido
  ([`BalanceRules`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/BalanceBuild.cs)).
- La potencia de cada buff **sale de los stats del que lo tira**, no de una tabla escrita a mano: el medidor
  llama al mismo `CreateMagicEffectPowerUp` que corre el servidor cuando un jugador aprieta la tecla.
- De cada clase se elige **la build que hace más fuerte a su buff**, porque un grupo busca al mejor buffeador
  que encuentra y el balance tiene que aguantar ese caso.

## Quién tira qué

| Buff | Clase | Build | Qué le hace al que lo recibe |
|---|---|---|---|
| **Greater Damage** | High Elf | arquería | daño plano a cada golpe |
| **Greater Defense** | High Elf | arquería | armadura |
| **Infinity Arrow** | High Elf | *(solo a sí misma)* | no consume flechas |
| **Swell Life** | Blade Master | energía | vida máxima |
| **Soul Barrier** | Grand Master | energía | reduce el daño recibido |
| **Expansion of Wizardry** | Grand Master | energía | daño mágico (no le sirve a una clase física) |
| **Increase Health** | Fist Master | energía | vitalidad |
| **Increase Block** | Fist Master | energía | tasa de defensa |
| **Damage Reflection** | Dimension Master | energía | devuelve parte del daño recibido |
| **Increase Critical Damage** | Lord Emperor | comando | daño extra en cada golpe crítico |
| **Blade Rhythm** | Duel Master | híbrida | **velocidad de ataque y de magia, multiplicativa** |

## Cuánto da cada uno (medido, no estimado)

Valores del último barrido — la tabla viva está en
[`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md), que se regenera con el medidor:

| Buff | Atributo | Valor | Duración |
|---|---|---|---|
| Greater Damage | Greater Damage Bonus | **+992** | 60 s |
| Greater Defense | Final Defense | +867 | 60 s |
| Increase Critical Damage | Critical Damage Bonus | **+134** | 62 s |
| Blade Rhythm | Attack Speed Increase | **×1,298** | 60 s |
| Swell Life | Swell Life Health Increase | ×1,306 | 72 s |
| Soul Barrier | Damage Receive Decrement | −46,2 % | 199 s |
| Increase Health | Total Vitality | +200 | 284 s |
| Increase Block | Defense Rate (PvM) | +240 | 284 s |
| Damage Reflection | Damage Reflection | 60 % | 180 s |
| Expansion of Wizardry | Minimum Wizardry Base Damage | +100 | 1.800 s |
| Infinity Arrow | consumo de munición | ×0 | 600 s |

**Los tres que mueven el reloj** de una clase física: Greater Damage (daño plano antes del multiplicador de
la skill), Increase Critical Damage (daño de los críticos) y Blade Rhythm (**+29,8 % de usos por minuto**,
que es lo mismo que +29,8 % de daño por segundo). El resto es supervivencia: no cambia el tiempo de matar,
y está igual en el escenario porque el escenario es *la party entera*, no la parte que hoy importa.

> ⚠️ **Greater Damage cambió de escala** al aplicar la Regla 3: escala con `(Fue + Agi + Vit + Ene) / 7` en
> vez de `Ene / 7`. Antes, una Elfa de arquería daba **+5**; ahora da **+992**, y cualquier Elfa da lo mismo.
> Es el cambio más grande de todo el escenario y hay que tenerlo presente al balancear las otras clases:
> **casi 1.000 de daño plano por golpe viene del buff, no del personaje.**

## Qué queda afuera, y por qué

| Qué | Por qué no entra |
|---|---|
| **Heal y Recovery** (Elfa) | rellenan vida y escudo; no cambian un golpe |
| **Innovation, Weakness, Killing Blow** | son debuffs *al mob*, con tirada de probabilidad y pocos segundos de duración: no son algo que una party mantenga puesto |
| **Berserker** (Summoner), **Defense** (DK/DL/MG) | son de uso propio: nadie los puede regalar |
| **Árbol de maestro** | fuera del alcance de todo el trabajo de balance |
| **Alas, pets, excellent, ancient, pociones** | ídem |

Si algún día se quiere medir con debuffs al mob, es un escenario **aparte**, no una variante de éste.

## Cómo se reproduce

| Pieza | Dónde |
|---|---|
| El roster de buffs, con la build de cada buffeador | [`PartyBuffs.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/PartyBuffs.cs) |
| Crear los buffeadores y aplicarlos | `PveBalanceWorld.ApplyPartyBuffsAsync` |
| El barrido que los usa y reporta segundos | [`BuffedTimeToKillHarness.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/BuffedTimeToKillHarness.cs) |

```bash
dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~BuffedTimeToKillHarness
```

Mide la High Elf por defecto. Para otra clase:
`PVE_BALANCE_CLASSES="Grand Master" dotnet test ...` — pero antes hay que mapear las animaciones de esa clase
en [`AttackTiming.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/AttackTiming.cs), o el medidor la saltea
en vez de inventarle un tiempo.

**Los buffs se refrescan cada diez usos** durante la medición: el más corto dura 60 segundos y un barrido
tarda minutos, así que sin eso media medición correría a medio buffear.

### El medidor responde dos preguntas, no una

| Pregunta | Cómo la mide |
|---|---|
| **Un objetivo**: ¿cuántos segundos tarda en matar al mob de referencia? | un monstruo a 1, 3 y 5 casillas |
| **Área**: ¿a cuántos les llega y cuánto tarda en limpiar un grupo? | 5 monstruos en cruz a 2 casillas, apuntando al del centro |

La segunda es la que hace falta para balancear las skills de spot de cualquier clase: contra un solo objetivo
todas las de área se leen bajas, y contra un grupo la que decide es cuántos alcanza. **La forma del grupo es
una decisión**: una fila favorece al cono, una columna favorece a la línea; el racimo en cruz es el punto medio
y es lo que usa el medidor. Está en `PveBalanceWorld.CreateMonsterSpotAsync` si algún día se quiere cambiar.

## El reloj: cómo se convierte daño en segundos

Esto cerraba el **hueco 13** de [`06-plan-de-validacion.md`](06-plan-de-validacion.md) ("velocidad de
animación — hueco crítico"). El servidor no marca el ritmo; lo marca la animación del cliente, y la fórmula
es del propio cliente:

```
segundos por uso = golpes de animación / (25 × velocidad de reproducción)
velocidad de reproducción = base de la acción + velocidad × 0,004
```

- `SetAttackSpeed` ([ZzzCharacter.cpp](../../MuMain/src/source/Engine/Object/ZzzCharacter.cpp)) da la base de
  cada acción: **0,30** el ataque con arco, **0,25** la pose de casteo de la Elfa.
- `BMD::PlayAnimation` avanza `PlaySpeed × FPS_ANIMATION_FACTOR` por cuadro y `CalcFPS` fija ese factor en
  `25 / FPS`: la animación avanza **25 × PlaySpeed golpes por segundo** a cualquier framerate.
- La cantidad de golpes de cada acción sale de `Player.bmd`: **7** para el ataque con arco (acción 50), la
  pose de casteo (151) y el disparo alto (131).

Encima de eso mandan dos topes: el **enfriamiento** de la skill (Ice Arrow, 8 s) y el mínimo del anti-cheat
(`max(60; 450 − velocidad × 1,2)` ms), que hoy nunca es el que manda.

⚠️ **`AttackSpeed` y `MagicSpeed` están topeadas en 200** por su propia definición en `Stats.cs`. Eso vuelve
inalcanzables los tramos lentos de la tabla del cliente (509+) y, de paso, deja sin efecto la calibración del
commit que unificó la agilidad (`65.000 de agilidad = 500 de velocidad`): con el tope, el techo real de
velocidad de ataque con arco es **3,9 usos por segundo**.

## Detalle que importa al balancear las otras clases

Sólo están mapeadas las animaciones de la Elfa. Antes de medir otra clase hay que leer su rama de
`SetPlayerAttack` / `SetPlayerMagic` en el cliente y anotar qué acción usa cada skill: **Multi-Shot, por
ejemplo, no usa el arco sino la pose de casteo**, así que corre con velocidad de *magia* y no de ataque —
un detalle que cambia su ritmo en un 40 % y que no se ve desde el servidor.
