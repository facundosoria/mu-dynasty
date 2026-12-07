# Handoff — balance de clases (estado al 2026-11-27)

> Para quien retome el balance. Resume **qué está hecho, qué está a medias y qué no se empezó**, clase
> por clase, y deja anotado lo que hay que tener en cuenta del **PVP** — que todavía **no se toca**,
> sólo se registra.
>
> Leé en este orden: este archivo → [`12-como-medir-una-clase.md`](12-como-medir-una-clase.md) (manual
> del medidor y las 10 trampas ya pisadas) → [`02-kits-por-clase.md`](02-kits-por-clase.md) (contrato y
> kit de cada clase) → [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) (los números medidos).

## ⚠️ Antes de empezar: dónde está el trabajo

El balance está commiteado por tema en la rama `feature/wiki` y se integra en `feature/upstream-sync`:
los rebalanceos de High Elf, Blade Master y Grand Master, el Blade Rhythm, el medidor entero
(`OpenMU/tests/MUnique.OpenMU.Tests/Balance/`), los update plug-ins y los docs 09-12.
**Está sólo en la máquina del autor hasta que se suba**: sin ese push, el compañero no tiene nada de
esto.

### Pendientes que deja este corte

- **El cambio del cuervo no tiene update plug-in**: Leadership ya no le da velocidad de ataque sólo en
  bases de datos nuevas; las existentes conservan la relación vieja.
- **La High Elf quedó fuera de contrato** tras integrar OpenMU upstream (ver la medición de abajo).

### Medición posterior a la integración de OpenMU upstream (2026-11-27)

Se corrió `BuffedTimeToKillHarness` con las cuatro clases y se regeneró
[`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md). **No se re-balanceó nada.** Builds de referencia:

| Clase | Resultado |
|---|---|
| High Elf (arquería) | Triple Shot 30,2 → **22,5 s** (contrato 30, −25 %) · Multi-Shot 48,4 → **24,7 s** a distancia 3 (contrato 50, −51 %) · Ice Arrow 40,0 s y Penetration 39,9 s siguen en contrato |
| Blade Master (fuerza) | las 15 filas en contrato |
| Grand Master (energía) | primera medición: las 18 filas en contrato |
| Lord Emperor | igual que antes: sin ajustar, mata en 2-4 s |

Contra un spot de 5 monstruos cambió además **a quién le pega cada skill de la elfa**:

| Skill | Antes | Ahora | Qué se ve en el código de upstream |
|---|---|---|---|
| Penetration | 1 de 5 | **5 de 5** | `AreaSkillAttackAction` agenda barridos de frente de onda para skills con golpes diferidos sin filtro de proyectiles, aunque sean `AreaSkillExplicitTarget` |
| Multi-Shot | 5 de 5 | **1 de 5** (5,9 golpes) | cada proyectil impacta al primer objetivo de su carril y se detiene |
| Triple Shot | 1 de 5 | 1 de 5 (el doble de golpes) | un golpe por proyectil |

Con esto el diseño del kit ("Multi-Shot es la única skill de área") **hoy no se cumple**. Hay que
decidirlo (código o datos) antes de volver a ajustar coeficientes. La columna "Medido" de la tabla de
estado y los porcentajes de las otras builds de la elfa son anteriores a esta integración.

## Alcance de lo hecho

- **Sólo PVE, sólo ofensiva**: cuánto tarda cada clase en matar al bicho de prueba (Iron Wheel, 17.000 de
  vida, 215 de defensa) a nivel 400 / 15 resets / 6.840 puntos, arma T5 común +13, con todos los buffs
  de party puestos.
- El contrato se mide en **segundos** (la skill principal de un objetivo: 30 s, tolerancia ±10 %), con el
  ritmo sacado de las animaciones reales del cliente (`player.bmd`).
- Se verifica contra **una build de referencia por clase** (`BalanceContract.ReferenceArchetypeFor`); las
  otras builds se miden y se informan, pero no se ajustan.
- Fuera de alcance hasta ahora: aguante/defensa, niveles bajos, PVP, alas, pets, excellent, ancient,
  árbol de maestro.

Comando del medidor (reescribe `10-tiempos-con-buffs.md` entero: **pasá siempre todas las clases ya
balanceadas**):

```bash
PVE_BALANCE_CLASSES="High Elf;Blade Master;Grand Master;Lord Emperor" dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~BuffedTimeToKillHarness
```

## Estado por clase

| Clase | Kit | Animaciones | Contrato | Coeficientes | Update plug-in | Medido | Buff de party | Falta |
|---|---|---|---|---|---|---|---|---|
| **High Elf** | ✅ | ✅ | ✅ | 🔴 re-medir | ✅ `RebalanceHighElfKitPlugIn` | 🔴 fuera de contrato (2026-11-27) | ✅ Greater Damage/Defense | Penetration pega en área y Multi-Shot a uno solo · re-ajustar · build pura agilidad arriba (decidir) |
| **Blade Master** | ✅ | ✅ | ✅ | ✅ + combo | ✅ `RebalanceBladeMasterKitPlugIn` | ✅ en contrato | ✅ Swell Life | Build energía 22-42 % arriba · fuerza-agi floja en Rageful Blow / Strike of Destruction |
| **Grand Master** | ✅ Blast principal, 3 de área | ✅ | ✅ | ✅ | ✅ `RebalanceGrandMasterKitPlugIn` + tests | ✅ en contrato (2026-11-27) | ✅ Soul Barrier, Expansion of Wizardry | Escribir su sección en `02-kits` (sigue diciendo "pendiente") |
| **Lord Emperor** | ✅ contrato con el cuervo | ✅ (incl. Earthshake montado) | ✅ | ❌ | ❌ | 🔴 mata en 2-4 s (objetivos 50-100 s) | ✅ Increase Critical Damage | Ajustar las 7 skills (factor ≈ ×0,03) · decidir cuánto del daño es del cuervo (comando: 8.195/s solo) · update plug-in · doc |
| **Dimension Master** | 🟡 contrato armado | ✅ | ✅ | ❌ | ❌ | ❌ | ✅ Damage Reflection | Curse pega la mitad que Wizardry · ajustar · update plug-in · medir |
| **Fist Master** | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | ✅ Increase Health / Block | **El más roto**: build vitalidad mata en 1 uso (`VitalitySkillMultiplier` ×6,7 + skills de 4 impactos). Ciclo completo |
| **Duel Master** | ❌ | ❌ | ❌ | ❌ | ❌ | ❌ | ✅ Blade Rhythm (nuevo) | Híbrida pega menos que las puras · decidir si entra Doppelganger Self Explosion · ciclo completo |

"Ciclo completo" = el checklist de la sección 6 de [`12-como-medir-una-clase.md`](12-como-medir-una-clase.md).

### Orden sugerido

1. **High Elf** — resolver el área de Penetration y Multi-Shot y volver a ajustar. **Grand Master** — sólo falta documentar.
2. **Lord Emperor** — el andamiaje está, faltan los números.
3. **Dimension Master**.
4. **Fist Master** y **Duel Master** desde cero.
5. Al cerrar Lord Emperor y Duel Master, **re-medir al Blade Master**: comparten los cinco básicos, Impale
   y Twisting Slash, y bajarlos para el BK ya les recortó daño (trampa 10 del doc 12).

## Pendientes que no son de una clase

| Tema | Estado | Dónde | Qué falta |
|---|---|---|---|
| Builds secundarias infladas | 🔴 | `SkillMultiplier = 2 + 0,001 × Energía` en DK/DL/RF | No se arregla por skill: hay que tocar la fórmula de la clase. **Decidirlo antes de DL, MG y RF**, que tienen el mismo patrón |
| Aguante entre clases | 🔴 sólo análisis | [`11-aguante-y-el-peso-del-set.md`](11-aguante-y-el-peso-del-set.md) | Armadura por build de 70 a 994. Construir el medidor de aguante y fijar el contrato de "golpes para morir" |
| Peso del set | 🔴 sólo análisis | doc 11 + [`03-refinamiento.md`](03-refinamiento.md) R2/R5 | Armaduras con %; Greater Defense (+867) vale 4,5 sets +6 |
| Refinamiento de armas | ✅ R3/R4/R6/R7/R8 | `03-refinamiento.md` | R9 (wiki) y R11 (escalador por fase) |
| Niveles bajos | 🔴 | — | Todo se midió a 400/15rr; la progresión no está medida |

## PVP — NO tocar todavía, sólo tenerlo en cuenta

**El PVP no es un sistema aparte.** La fórmula de daño es la misma
(`AttackableExtensions.CalculateDamageAsync`), así que **cada coeficiente de skill, divisor de stats,
rise de arma y buff que se cambió para PVE ya se movió también en PVP**. Nadie lo midió.

### Lo único propio del PVP (verificado en código)

| Mecanismo | Dónde | Nota |
|---|---|---|
| `AttackRatePvp` / `DefenseRatePvp` | `AttackableExtensions.cs:643-644` | probabilidad de acierto |
| `DefensePvp` | `AttackableExtensions.cs:665` | defensa que se resta |
| `FinalDamageIncreasePvp` + bono de maestría PVP | `AttackableExtensions.cs:270-273` | **no aplica a `AttackerSurrogate`** (cuervo y pets) |
| Escudo SD y `ShieldBypassChance` | `AttackableExtensions.cs:320` | |
| Duelo clásico ×0,6 | `AttackableExtensions.cs:76-79` | sólo si el defensor no tiene SD |
| Penalización ×0,3 `Overrates` | `AttackableExtensions.cs:205` | **sólo PVE** — en PVP no existe |
| `PowerUpChancePvp` / `PowerUpDurationPvp` / `PowerUpsPvp` | `AttackableExtensions.cs:348-355` | efectos de skills con valores propios para PVP |

Son las únicas palancas que mueven el PVP **sin** romper el contrato PVE ya cerrado.

### Riesgos PVP que ya dejó el trabajo PVE

| Riesgo | Por qué importa en PVP |
|---|---|
| **Daño por golpe pensado contra 17.000 de vida** | Los personajes tienen 1.900-3.000 de vida (salvo Fist Master vitalidad: 13.000). Lo que es un golpe normal contra el bicho puede ser un one-shot entre jugadores |
| **Armadura 10× entre builds** (doc 11) | En PVP la defensa sí resta: las builds de agilidad (Elfa) van a ser mucho más duras que las de fuerza |
| **Buffs planos de party** | Greater Defense +867, Soul Barrier −46 % de daño recibido, Increase Health +200 Vit: con party el PVP puede volverse inmortal |
| **Damage Reflection 0,6** (Dimension Master) | Reflejar 60 % es tolerable contra bichos y enorme contra jugadores |
| **Blade Rhythm +30 % de velocidad** | Más usos por segundo = más daño por segundo y más presión de enfriamientos |
| **Ice Arrow bloquea el teleport del mago** | Mecánica puramente PVP metida en un kit PVE |
| **Enfriamientos de skills** (commit `b2f18212`) | Pesan mucho más en PVP que en PVE |
| **Grand Master: Evil Spirit, Twister y Flame ya no pierden acierto con la distancia** | Más daño garantizado a rango 6-7 contra jugadores |
| **Cuervo del Dark Lord** | Pega aparte y no recibe `FinalDamageIncreasePvp`; hay que ver cuánto pesa contra un jugador |
| **Fist Master vitalidad** | Mucha vida **y** mucho daño a la vez: el peor caso para PVP |
| **Builds de energía (BK) y agilidad (Elfa)** que quedaron arriba del contrato | En PVP van a ser las dominantes |

### Cuando se abra el PVP

- Empezar leyendo la sección "Aviso sobre el PVP" de [`02-kits-por-clase.md`](02-kits-por-clase.md) y
  este archivo, **no** suponer que el PVE quedó aislado.
- Primero cerrar las 7 clases en PVE y el aguante (doc 11): sin eso, cualquier medición de PVP mide un
  estado que va a cambiar.
- El medidor ya tiene casi todo para un duelo: `PveBalanceWorld` arma jugadores con builds y buffs reales,
  y `CalculateDamageAsync` funciona igual de jugador a jugador. Falta un harness tipo
  "segundos para matar a otra clase" (matriz 7×7), con y sin SD, con y sin buffs.
- Ajustar sólo con las palancas propias del PVP de la tabla de arriba.
