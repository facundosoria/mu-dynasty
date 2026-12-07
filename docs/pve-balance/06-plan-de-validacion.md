# 06 — Plan de validación: qué mide cada capa y dónde están los huecos

> Responde a una pregunta concreta: **¿un bot da los mismos números que la medición virtual?** Si los da,
> nos quedamos con lo virtual, que tarda minutos en vez de horas.
>
> La respuesta corta está más abajo y no es la esperada: **van a coincidir, y esa coincidencia no prueba
> lo que parece**.

---

## 1. Hay tres caminos de ataque, no dos

| Camino | Quién lo usa | Recorrido |
|---|---|---|
| **A · Harness** | el test offline | `CalculateDamageAsync` directo |
| **B · Bot** | `BotPlayer` (sin conexión) | `GetAttackablesInRange(destino, alcance)` → un `AttackByAsync` por monstruo → `CalculateDamageAsync` |
| **C · Cliente real** | un jugador | paquete → `AreaSkillAttackHandlerPlugIn` → **`AreaSkillAttackAction`** → `AttackByAsync` → `CalculateDamageAsync` |

Evidencia: el bot arma su propia lógica de área en
[CombatHandler.cs:638-662](../../OpenMU/src/GameLogic/Offline/CombatHandler.cs:638) — un `AttackByAsync`
por monstruo en rango y nada más. Y `AreaSkillAttackAction` **solo se instancia desde los
`AreaSkillAttackHandlerPlugIn*` de `GameServer/MessageHandler`**, o sea únicamente desde un paquete de
cliente.

### Lo que eso implica

Los tres terminan en la misma función de daño. **El daño por golpe va a coincidir en los tres por
construcción** — no es una validación, es la misma línea de código ejecutada tres veces.

Lo que cambia entre caminos es **cuántos golpes entran** y **cada cuánto**:

| | A · Harness | B · Bot | C · Cliente |
|---|---|---|---|
| Daño por golpe | real | real | real |
| Frustum (dirección) | ✗ | ✗ | ✓ |
| Acierto según distancia (`0,7^dist`) | ✗ | ✗ | ✓ |
| Impactos mín/máx por objetivo | ✗ | ✗ | ✓ |
| Impactos por uso (Earthshake 9-15) | ✗ | ✗ | ✓ |
| Golpes deferidos por distancia | ✗ | ✗ | ✓ |
| Ritmo de ataque | ninguno | **fijo 500 ms para todos** | animación real |
| Combo, maná, munición, movimiento | ✗ | ✓ | ✓ |

**El bot no valida la capa de área.** Es una tercera implementación, más parecida a mi harness que a un
jugador. Si comparo A contra B para Earthshake, los dos van a decir "1 impacto" y los dos van a estar
mal.

> **Conclusión sobre la pregunta original**: el experimento vale la pena igual, pero como **control de
> cableado**, no como validación del modelo. Si A y B difieren, hay un bug en cómo armo los personajes.
> Si coinciden, solo sé que armé bien los personajes — no sé si el modelo predice el juego.
> Para eso hace falta C.

---

## 2. Inventario de huecos

Todo lo que puede mover el resultado, con qué capa lo puede medir. El objetivo es que no quede ninguno
sin dueño.

| # | Factor | ¿Afecta qué? | A | B | C | Estado |
|---|---|---|---|---|---|---|
| 1 | Divisores stat→daño por clase | daño/golpe | ✓ | ✓ | ✓ | **medido** |
| 2 | `SkillMultiplier` de clase | daño/golpe | ✓ | ✓ | ✓ | **medido** |
| 3 | `VitalitySkillMultiplier` del RF | daño/golpe | ✓ | ✓ | ✓ | **medido** |
| 4 | Rise del arma por tier y refinamiento | daño/golpe | ✓ | ✓ | ✓ | **medido** |
| 5 | Crítico / excelente / doble daño | daño/golpe | ✓ | ✓ | ✓ | **medido** |
| 6 | Acantilado `Overrates` | daño/golpe | ✓ | ✓ | ✓ | **medido** (ninguno cae) |
| 7 | Defensa y resistencias del mob | daño/golpe | ✓ | ✓ | ✓ | **medido** |
| 8 | `NumberOfHitsPerAttack` (RF ×4) | golpes/uso | parcial | ✗ | ✓ | **dudoso** |
| 9 | Frustum: dirección y ancho del cono | golpes/uso | ✗ | ✗ | ✓ | **hueco** |
| 10 | Acierto decreciente por distancia | golpes/uso | ✗ | ✗ | ✓ | **hueco** |
| 11 | Impactos mín/máx por objetivo | golpes/uso | ✗ | ✗ | ✓ | **hueco** |
| 12 | Impactos por uso repartidos en área | golpes/uso | ✗ | ✗ | ✓ | **hueco** |
| 13 | Velocidad de animación | usos/seg | ✅ | ✗ | ✓ | **cubierto por modelo** — ver abajo |
| 14 | Alcance: caminar hasta el objetivo | usos/seg | ✗ | ✓ | ✓ | **hueco** |
| 15 | Combo (`ComboBonus` = 0,5×(Fue+Agi+Ene)) | daño/golpe | ✗ | ✓ | ✓ | **hueco** |
| 16 | Maná / AG: sostener el ataque | usos/seg | ✗ | ✓ | ✓ | **hueco** |
| 17 | Munición de la Elfa se consume | usos/seg | ✗ | ✓ | ✓ | **hueco** |
| 18 | Arma exigida por la skill | validez de la fila | ✗ | ✓ | ✓ | **hueco** |
| 19 | Cuervo del Dark Lord | daño total | ✗ | ✓ | ✓ | **hueco** |
| 20 | Varios objetivos a la vez (farmeo) | valor real del área | ✗ | ✓ | ✓ | **hueco** |

**Siete huecos los cubre el bot** (14, 15, 16, 17, 18, 19, 20) — más de lo que yo suponía. **Cinco solo
los cubre el cliente** (9, 10, 11, 12, 13). Y el 13 es el que decide el objetivo del plan.

### El hueco 13 ya no está abierto: se modeló

No hizo falta el cliente real para cerrarlo, porque **la fórmula del ritmo está en el código del cliente** y
se puede reproducir: `AttackTiming.cs` calcula
`golpes de animación / (25 × (base de la acción + velocidad × 0,004))`, con los golpes leídos de `Player.bmd`
y las bases de `SetAttackSpeed`. Con eso, el barrido de
[`10-tiempos-con-buffs.md`](10-tiempos-con-buffs.md) informa **segundos de muerte**, que es la unidad del
contrato. Detalle en [`09-buffs-de-party.md`](09-buffs-de-party.md).

Sigue siendo un **modelo**, no una medición: falta cronometrar en el juego (columna C) para confirmar que no
hay ningún retardo extra entre animación y paquete. Y sólo están mapeadas las animaciones de la Elfa.

---

## 3. Experimentos

Cada uno dice qué mide, cómo, y **qué significaría cada resultado** — eso último es lo que evita que un
número lindo se interprete mal.

### E1 — Control de cableado: bot contra harness

**Mide**: que los personajes estén construidos igual en los dos lados (stats, arma, rise, skills).
**Cómo**: un personaje por clase, skill de **un solo objetivo** (nada de área), un solo monstruo,
sin combo. Se compara daño medio por golpe.
**Resultado esperado**: idéntico dentro del ruido estadístico (<1 %).

- **Coinciden** → el cableado está bien. No prueba nada más.
- **Difieren** → hay un bug en cómo el harness arma el personaje. Es un hallazgo valioso y hay que
  encontrarlo antes de seguir.

### E2 — La capa de área: harness contra cliente real

**Mide**: los huecos 8 a 12, que hoy hacen que Earthshake, Lightning Shock, Evil Spirit, Flame, Twister
y Triple Shot estén mal en la tabla.
**Cómo**: cliente real contra el dummy, misma skill, a **distancia 1, 3, 5 y alcance máximo**, y con el
objetivo al frente y de costado. Se cuentan impactos y daño total por uso.
**Por qué importa**: Evil Spirit tiene acierto `0,7^distancia` — a 6 casillas entra el 12 %. Si eso es
así, el mago está aún peor de lo medido.

### E3 — El hueco crítico: velocidad de animación

**Mide**: usos por segundo reales de cada clase y cada skill.
**Cómo**: cliente real, dummy que no se mueve ni pega, cronómetro sobre N usos.
**Caso decisivo**: la Elfa con **Starfall contra Multi-Shot**, mismo personaje. Multi-Shot pega la mitad
por golpe; si empata o gana en tiempo, queda demostrado que el daño por golpe no alcanza para juzgar a
nadie y hay que rehacer la comparación entre clases sobre DPS.

### E3b — El escenario de spot: varios monstruos a la vez

**Mide**: el valor real de las skills de área, que contra un solo monstruo se lee al revés (hueco 20).
**Cómo**: un grupo de monstruos de referencia agrupado como un spot real (una zona de ~4 casillas de
radio), la misma skill, contando **daño total por uso** y **monstruos muertos por minuto**.
**Por qué es obligatorio**: el balance son dos escenarios, spot y mini boss (ver
[`01-builds-y-skills.md`](01-builds-y-skills.md)). Todo lo medido hasta ahora es el de mini boss. Sin esto,
la mitad del objetivo no tiene números y skills como Multi-Shot, Earthshake y Lightning Shock quedan
juzgadas por su peor caso.

Se puede medir **offline**: la acción real de área ya reparte los impactos entre los objetivos que
encuentra, así que alcanza con poner varios monstruos en el mapa de test. No hace falta el cliente para
esta parte — sí para el ritmo.

### E4 — Sostenido: bot farmeando horas

**Mide**: huecos 14 a 20 juntos, en condiciones de juego.
**Cómo**: un bot por build, misma zona, mismo tiempo, contar kills. Como **todos los bots tienen la misma
cadencia fija de 500 ms**, esto aísla el daño de la velocidad: las diferencias que salgan son de daño,
maná, alcance y área, no de animación.
**Es un control, no la medición principal.**

### E5 — Calibración

**Mide**: si el harness puede predecir el tiempo de muerte.
**Cómo**: con E2 y E3 se arma un factor por clase y skill: `tiempo = vida / (daño_por_uso × usos_por_seg)`.
Se compara contra el cronómetro de E3.
**Criterio de aceptación**: error menor al 15 %.

- **Menos de 15 %** → **se usa solo lo virtual** para iterar el balance, y el cliente queda para
  confirmar al final de cada ronda. Que es exactamente lo que buscás.
- **Más de 15 %** → falta un factor. Volver al inventario de huecos y buscar cuál.

---

## 4. Orden y costo

| | Experimento | Necesita | Costo |
|---|---|---|---|
| 1º | **E1** control de cableado | nada nuevo | bajo |
| 2º | **E2** capa de área | dummy + cliente | medio |
| 3º | **E3** animación | dummy + cliente | medio |
| 4º | **E5** calibración | E2 + E3 | bajo |
| opcional | **E4** sostenido | bots configurados | alto en tiempo, bajo en atención |

El dummy es prerrequisito de E2 y E3, así que es lo primero a construir de verdad.

**Lo que E1 no puede hacer** es lo que la pregunta original buscaba — descartar el cliente y quedarse con
lo virtual. Eso lo decide **E5**, y E5 necesita el cliente al menos una vez. La buena noticia: una vez
calibrado, el cliente deja de hacer falta para cada iteración.

---

## 5. Qué falta corregir en el harness pase lo que pase

Independiente de los experimentos, hay dos cosas mal hoy:

1. **Las skills de área se miden como un solo impacto.** El harness llama a `CalculateDamageAsync` y
   multiplica por `NumberOfHitsPerAttack`, que no es lo que hace `AreaSkillAttackAction`. Se arregla
   manejando la acción real en vez de la función de daño.
2. **El combo nunca se aplica** (`isCombo: false` siempre). Para el Dark Knight, `ComboBonus` vale
   `0,5 × (Fue + Agi + Ene)` ([ClassDarkKnight.cs:74](../../OpenMU/src/Persistence/Initialization/CharacterClasses/ClassDarkKnight.cs:74)),
   o sea unos **3.100 puntos de daño extra** con la build de energía (Fue 3.552 + Agi 420 + Ene 2.226).
   Contra los 5.110 que pega su mejor skill, no es un detalle.
