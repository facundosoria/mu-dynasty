# 11 — Aguante entre clases y el peso del set

> **Estado: analizado, no implementado ni medido.** Este documento existe para retomar el tema en otra sesión
> sin volver a derivar nada. Los números de acá salen de las fórmulas del servidor (leídas del código), **no
> de una medición**: el medidor de balance sólo mira el daño que se hace, no el que se recibe.
>
> Lo que sí está medido y cerrado es el lado ofensivo: [`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md).

## El objetivo, en las palabras del dueño del proyecto

1. **El aguante de los personajes tiene que ser más o menos parejo entre clases.** Si es parejo para todos,
   balancearlo después es más fácil.
2. **El set tiene que ser muy importante en el juego.** El ejemplo concreto: *para matar bichos de nivel 82
   habría que tener el set +6; sin él, que casi te maten de un golpe.*

Las dos cosas están hoy **rotas**, y por razones distintas.

## Problema 1 — el aguante no es parejo: lo decide la agilidad

Desde el commit `cb677fe5` todas las clases convierten agilidad en defensa **al mismo ritmo**:

```
DefenseBase   = Agilidad / 3        (unificado para las siete clases)
DefenseFinal  = 0,5 × DefenseBase   → armadura efectiva = Agilidad / 6
DefensePvm    = DefenseFinal
DefenseRatePvm = Agilidad / 3       (probabilidad de que le acierten)
```

Igualar el **precio por punto** no iguala el **resultado por build**, porque las builds compran cantidades
muy distintas del mismo stat. Con el roster de [`BalanceBuilds.cs`](../../OpenMU/tests/MUnique.OpenMU.Tests/Balance/BalanceBuilds.cs)
(nivel 400, 15 resets, 6.840 puntos):

| Arquetipo | Agilidad | Armadura *(Agi/6)* | Vida | Con Greater Defense (+867) |
|---|---|---|---|---|
| High Elf pura agilidad | 5.965 | **994** | 1.879 | 1.861 |
| **High Elf arquería** | 4.303 | **717** | 1.879 | 1.584 |
| Fist Master fuerza-agi | 3.744 | 624 | 2.017 | 1.491 |
| Grand Master energía-agi | 3.190 | 532 | 1.870 | 1.399 |
| Blade Master fuerza-agi | 2.636 | 439 | 2.995 | 1.306 |
| **Blade Master fuerza** | 420 | **70** | 2.995 | 937 |
| Grand Master energía | 418 | 70 | 1.870 | 937 |
| Lord Emperor fuerza | 420 | 70 | ? | 937 |
| Fist Master vitalidad | 420 | 70 | 13.057 | 937 |

**10x de diferencia en armadura**, y la vida sólo compensa 1,6x entre los extremos (salvo la build de
vitalidad del Fist Master, que es otra historia).

**La causa de fondo**: para la Elfa la agilidad es **daño** (`ArcheryMin = Agi/7 + Fue/14`), **velocidad de
ataque** y **armadura**, todo del mismo punto. Para el Blade Master de fuerza es un stat que le saca daño.
Es el mismo problema que la Regla 3 resolvió para los buffs, pero por el lado de la defensa.

> ⚠️ Las vidas de Lord Emperor, Duel Master y Dimension Master no están calculadas acá: cada clase tiene su
> propia fórmula (`MaximumHealth` en su `Class*.cs`). La Elfa es `39 + Nivel + 2×Vit`, el Dark Knight
> `35 + 2×Nivel + 3×Vit`. Hay que completarlas.

## Problema 2 — el set no pesa: los stats lo aplastan

Lo que aporta un set, hoy:

| Fuente | Defensa |
|---|---|
| Refinamiento **+6** | **+18 por pieza** → 5 piezas = **+90** *(tabla `DefenseIncreaseByLevel`: 0, 3, 6, 9, 12, 15, **18**, 21, 24, 27, 31, 36, 42, 49, 57, 66)* |
| Base de un set de ese tramo | ≈ 100 en total |
| **Total set +6** | **≈ 190** |

Contra eso:

- una Elfa de 400/15rr tiene **717 de armadura sólo por stats** → el set es el **21 %** de su defensa;
- **Greater Defense sola le da +867**, o sea **4,5 veces lo que aporta el set +6 entero**;
- para que 350 de daño sean un one-shot hace falta tener menos de 350 de vida, y a nivel 400 hay 1.900-3.000.

**Donde el diseño sí funciona hoy es en el tramo del bicho**: una Elfa de nivel ~80 tiene ~200 de agilidad →
**33 de armadura** y ~320 de vida. Un bicho de 82 la mata de un golpe. Con el set +6 (190 de defensa) come 160
por golpe y aguanta 2. Es exactamente el efecto buscado. **Lo que lo rompe es la inflación de stats de los
resets, no la defensa en sí.**

### Los bichos de nivel 82, para tener el número a mano

| Monstruo | Daño | Vida | Cada cuánto pega | Defensa | Tasa de ataque |
|---|---|---|---|---|---|
| Iron Rider (Kanturu) | 335-365 | 18.000 | 1,5 s | 250 | 490 |
| Queen Rainer (Icarus) | 305-350 | 19.000 | 1,4 s | 230 | 475 |
| Rogue Centurion 5 (Kalima 5) | — | — | — | — | — |

Referencia del lado ofensivo: Iron Wheel, nivel 80, 17.000 de vida, 215 de defensa, pega 280-330 cada 1,4 s.

## Las palancas que hay, y qué rompe cada una

| # | Palanca | Qué arregla | Qué rompe |
|---|---|---|---|
| 1 | **Achatar la armadura por stats** (bajar el factor `Agi/3`, o rendimientos decrecientes arriba de X) y subir la defensa de los items | las dos cosas: empareja clases **y** le devuelve peso al set | toca a las siete clases a la vez; hay que re-medir el aguante entero |
| 2 | **Subir el daño de los bichos por tramo** | que el equipo gatee contenido a nivel alto | un personaje sin set queda fuera de todo contenido, no sólo del suyo |
| 3 | **Empinar la tabla de refinamiento** (`DefenseIncreaseByLevel`) | el salto +0 → +6 → +9 se nota | no arregla el desbalance entre clases |
| 4 | **Revisar Greater Defense** (+867 plano) | hoy vale 4,5 sets +6; achatarla le devuelve valor al equipo | la Elfa pierde parte de su aporte al grupo |
| 5 | **No tocar nada y aceptar** que el equipo importa sólo en el tramo bajo | cero trabajo | contradice el objetivo 2 |

**Observación que conviene no perder**: los buffs planos (Greater Defense +867, Increase Health +200 de
vitalidad) **achatan** las diferencias entre clases, mientras que la armadura por agilidad las **amplía**.
Cualquier arreglo que empareje el aguante tiene que mirar las dos cosas juntas, o el resultado cambia según
haya party o no.

## Qué hay que construir para poder decidir con números

El medidor de aguante es el espejo del contrato ofensivo, y el andamiaje ya está hecho: mismo mundo, mismos
buffs, mismo mob. Falta:

| Pieza | Dónde | Detalle |
|---|---|---|
| **Nivel y resets por escenario** | `BalanceBuild` / `BalanceRules` | hoy son constantes globales (400 / 15). El presupuesto de puntos es `resets × 300 + (nivel − 10) × 6`, así que un nivel 80 sin resets tiene **420 puntos**, no 6.840 |
| **Equipar un set completo** | `PveBalanceWorld.EquipAsync` | 5 piezas (casco, armadura, pantalón, guantes, botas) de un set, a un refinamiento dado. Hoy la armadura está deliberadamente ausente porque no cambia el daño que se **hace** |
| **Daño del bicho al jugador** | nuevo `SurvivabilityHarness` | `monster.CalculateDamageAsync(player, null, false)` — la firma es `attacker.CalculateDamageAsync(defender, …)`, e `IsAttackSuccessfulTo` ya tira la probabilidad de acierto contra la tasa de defensa |
| **El reporte** | `docs/pve-balance/12-aguante.md` | **golpes para morir** (el número principal) y **segundos** al lado (golpes × `AttackDelay` del mob), por clase × tramo × set |

### Decisiones ya tomadas para ese medidor

- **Se mide por tramo de nivel**, no sólo a 400/15rr: es el único escenario donde el set decide algo. La fila
  de 400/15rr se reporta igual, para que se vea dónde el equipo deja de importar.
- **El número del contrato son golpes para morir**, porque es directo para "o tenés el set o morís" y no
  depende de cada cuánto pega el bicho. Los segundos van al lado.
- Tramos propuestos: **nivel 80 sin resets** (contra el bicho de 82), **nivel 200 sin resets**, y
  **nivel 400 / 15 resets**. Equipo: **sin set**, **set +0**, **set +6**, cada uno con y sin buffs de party.

### Lo que falta decidir

| Qué | Por qué importa |
|---|---|
| **Cuántos golpes tiene que aguantar** con set +6 y cuántos sin él | es el contrato; sin ese número la medición no tiene contra qué comparar. Un punto de partida razonable: sin set 1-2 golpes, con set +6 unos 10 |
| **Qué set es "el set" de cada tramo** | hay varios por nivel y no todos tienen la misma defensa base |
| **Si el aguante se mide desnudo o buffeado** | con Greater Defense puesta, hoy **todas** las clases son inmunes a un bicho de 82; el escenario buffeado puede necesitar su propio objetivo |
| **Si se toca la armadura por stats** (palanca 1) | es el cambio que empareja clases, y obliga a re-medir todo el aguante — pero **no** afecta al contrato ofensivo ya cerrado de la Elfa |

## Lo que este trabajo **no** toca

El contrato ofensivo de la Elfa ya está cerrado y medido (30 / 40 / 40 / 50 segundos). La defensa no entra en
ese cálculo: el daño que hace un personaje no depende de su armadura. **Cambiar cualquier cosa de este
documento no invalida los coeficientes de la Elfa.**
