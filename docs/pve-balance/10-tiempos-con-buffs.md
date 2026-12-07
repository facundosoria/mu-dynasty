# 10 — Tiempos de muerte con todos los buffs de party

> Generado por `OpenMU/tests/MUnique.OpenMU.Tests/Balance/BuffedTimeToKillHarness.cs`.
> **No editar a mano: regenerar** con
> `PVE_BALANCE_CLASSES="High Elf;Blade Master" dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~BuffedTimeToKillHarness`.

El escenario está definido en [`09-buffs-de-party.md`](09-buffs-de-party.md) y el contrato de
segundos en [`02-kits-por-clase.md`](02-kits-por-clase.md).

Condiciones: nivel 400, 15 resets, 6,840 puntos, arma T5 común +13,
contra **Iron Wheel** (17,000 de vida). Los buffeadores son personajes de las
mismas condiciones, así que la potencia de cada buff sale de sus propios stats.

## Los buffs puestos

| Buff | Lo tira | Build | Atributo | Valor | Cómo suma | Duración |
|---|---|---|---|---|---|---|
| Greater Damage | High Elf | arqueria | Greater Damage Bonus | 991.857 | AddRaw | 60 s |
| Greater Damage | High Elf | arqueria | Greater Damage Bonus | 1.000 | Multiplicate | 60 s |
| Greater Defense | High Elf | arqueria | Greater Defense Bonus | 867.250 | AddRaw | 60 s |
| Greater Defense | High Elf | arqueria | Greater Defense Bonus | 1.000 | Multiplicate | 60 s |
| Swell Life | Blade Master | energia | Swell Life Health Increase | 1.306 | AddRaw | 72 s |
| Soul Barrier | Grand Master | energia | Soul Barrier Damage Receive Decrement | 0.462 | AddRaw | 199 s |
| Soul Barrier | Grand Master | energia | Soul Barrier Mana Toll Per Received Hit | 238.800 | AddRaw | 199 s |
| Increase Health | Fist Master | energia | Total Vitality | 200.000 | AddFinal | 180 s |
| Increase Block | Fist Master | energia | Increase Block Bonus | 100.000 | AddFinal | 180 s |
| Damage Reflection | Dimension Master | libro | Damage Reflection | 0.600 | AddRaw | 180 s |
| Increase Critical Damage | Lord Emperor | comando | Critical Damage Bonus | 141.847 | AddRaw | 117 s |
| Blade Rhythm | Duel Master | hibrida | Attack Speed Increase | 0.298 | AddRaw | 60 s |
| Expansion of Wizardry | Grand Master | energia | Minimum Wizardry Base Damage | 100.000 | AddRaw | 1,800 s |

## Velocidad: desnuda contra buffeada

La única que mueve la aguja es **Blade Rhythm** del Duel Master, que multiplica las dos velocidades.

| Clase | Arquetipo | Vel. ataque | Con buffs | Vel. magia | Con buffs |
|---|---|---|---|---|---|
| Blade Master | fuerza | 43 | 56 | 61 | 79 |
| Blade Master | energia | 43 | 56 | 61 | 79 |
| Blade Master | fuerza-agi | 60 | 78 | 172 | 200 |
| Grand Master | energia | 33 | 43 | 72 | 93 |
| Grand Master | energia-agi | 55 | 71 | 200 | 200 |
| Grand Master | mixta | 46 | 60 | 200 | 200 |
| High Elf | arqueria | 78 | 101 | 131 | 170 |
| High Elf | arqueria-agi | 91 | 118 | 164 | 200 |
| Lord Emperor | fuerza | 43 | 56 | 82 | 106 |
| Lord Emperor | comando | 43 | 56 | 82 | 106 |
| Lord Emperor | fuerza-agi | 56 | 73 | 200 | 200 |


## El cuervo

El cuervo del Dark Lord no es una fila de la tabla de skills: pega en su propio reloj, en paralelo a
la tecla que apriete el jugador. Por eso su unidad es **daño por segundo**, y por eso la clase se
contrata *junto con él* — igual que la referencia del Blade Master es el combo y no una skill.

El ciclo sale de `RavenCommandManager.AttackDelay` = `max(100; 1500 − velocidad × 10)` ms, y los
golpes por ciclo de su 30 % de ataque en área: `0,7 × 1 + 0,3 × 3` = **1.6**. El daño no está
modelado: sale de `CalculateDamageAsync` por el mismo `AttackerSurrogate` con el que pega el pet.

⚠️ Medido con el cuervo a **nivel 50**, que es su máximo. Es el techo de su aporte:
uno de nivel más bajo da menos, y las skills —afinadas contra este número— no crecen para taparlo.

| Clase | Arquetipo | Liderazgo | Vel. | Ciclo | Aciertos | Daño/ataque | **Daño/s** | Solo el cuervo |
|---|---|---|---|---|---|---|---|---|
| Lord Emperor | fuerza | 1,410 | 60 | 900 ms | 86 % | 1,123 | **1,996** | 8.5 s |
| Lord Emperor | comando | 3,072 | 60 | 900 ms | 86 % | 1,474 | **2,620** | 6.5 s |
| Lord Emperor | fuerza-agi | 579 | 60 | 900 ms | 86 % | 938 | **1,667** | 10.2 s |

### El conjunto: skill + cuervo

Lo que la clase debe de verdad. `Skill sola` es la columna de arriba; `Conjunto` es
`vida / (daño por segundo de la skill + daño por segundo del cuervo)`.

| Clase | Arquetipo | Skill | Dist | Skill sola | **Conjunto** | Cuánto pone el cuervo |
|---|---|---|---|---|---|---|
| Lord Emperor | fuerza | Falling Slash | 1 | 116.6 s | **7.9 s** | 93 % |
| Lord Emperor | fuerza | Falling Slash | 3 | 116.6 s | **7.9 s** | 93 % |
| Lord Emperor | fuerza | Lunge | 1 | 101.9 s | **7.9 s** | 92 % |
| Lord Emperor | fuerza | Uppercut | 1 | 108.2 s | **7.9 s** | 93 % |
| Lord Emperor | fuerza | Cyclone | 1 | 101.7 s | **7.9 s** | 92 % |
| Lord Emperor | fuerza | Slash | 1 | 115.1 s | **7.9 s** | 93 % |
| Lord Emperor | fuerza | Force | 1 | 2.1 s | **1.7 s** | 20 % |
| Lord Emperor | fuerza | Force | 3 | 2.1 s | **1.7 s** | 20 % |
| Lord Emperor | fuerza | Fire Burst | 1 | 2.0 s | **1.6 s** | 19 % |
| Lord Emperor | fuerza | Fire Burst | 3 | 2.0 s | **1.6 s** | 19 % |
| Lord Emperor | fuerza | Fire Burst | 5 | 2.0 s | **1.6 s** | 19 % |
| Lord Emperor | fuerza | Earthshake | 1 | 3.7 s | **2.6 s** | 30 % |
| Lord Emperor | fuerza | Earthshake | 3 | 3.6 s | **2.5 s** | 30 % |
| Lord Emperor | fuerza | Earthshake | 5 | 3.6 s | **2.5 s** | 30 % |
| Lord Emperor | fuerza | Electric Spike | 1 | 2.6 s | **2.0 s** | 24 % |
| Lord Emperor | fuerza | Electric Spike | 3 | 2.7 s | **2.1 s** | 24 % |
| Lord Emperor | fuerza | Electric Spike | 5 | 2.6 s | **2.0 s** | 23 % |
| Lord Emperor | fuerza | Force Wave | 1 | 2.1 s | **1.7 s** | 19 % |
| Lord Emperor | fuerza | Force Wave | 3 | 2.1 s | **1.7 s** | 19 % |
| Lord Emperor | fuerza | Fire Scream | 1 | 1.9 s | **1.6 s** | 18 % |
| Lord Emperor | fuerza | Fire Scream | 3 | 1.9 s | **1.6 s** | 18 % |
| Lord Emperor | fuerza | Fire Scream | 5 | 1.9 s | **1.6 s** | 18 % |
| Lord Emperor | fuerza | Chaotic Diseier | 1 | 2.4 s | **1.8 s** | 22 % |
| Lord Emperor | fuerza | Chaotic Diseier | 3 | 2.4 s | **1.9 s** | 22 % |
| Lord Emperor | fuerza | Chaotic Diseier | 5 | 2.4 s | **1.8 s** | 22 % |
| Lord Emperor | comando | Falling Slash | 1 | 146.0 s | **6.2 s** | 96 % |
| Lord Emperor | comando | Falling Slash | 3 | 145.8 s | **6.2 s** | 96 % |
| Lord Emperor | comando | Lunge | 1 | 127.3 s | **6.2 s** | 95 % |
| Lord Emperor | comando | Uppercut | 1 | 135.2 s | **6.2 s** | 95 % |
| Lord Emperor | comando | Cyclone | 1 | 127.5 s | **6.2 s** | 95 % |
| Lord Emperor | comando | Slash | 1 | 144.4 s | **6.2 s** | 96 % |
| Lord Emperor | comando | Force | 1 | 2.7 s | **1.9 s** | 30 % |
| Lord Emperor | comando | Force | 3 | 2.7 s | **1.9 s** | 29 % |
| Lord Emperor | comando | Fire Burst | 1 | 2.5 s | **1.8 s** | 28 % |
| Lord Emperor | comando | Fire Burst | 3 | 2.5 s | **1.8 s** | 28 % |
| Lord Emperor | comando | Fire Burst | 5 | 2.5 s | **1.8 s** | 28 % |
| Lord Emperor | comando | Earthshake | 1 | 4.0 s | **2.5 s** | 38 % |
| Lord Emperor | comando | Earthshake | 3 | 4.0 s | **2.5 s** | 38 % |
| Lord Emperor | comando | Earthshake | 5 | 3.9 s | **2.4 s** | 37 % |
| Lord Emperor | comando | Electric Spike | 1 | 2.9 s | **2.0 s** | 31 % |
| Lord Emperor | comando | Electric Spike | 3 | 2.8 s | **2.0 s** | 30 % |
| Lord Emperor | comando | Electric Spike | 5 | 2.7 s | **1.9 s** | 30 % |
| Lord Emperor | comando | Force Wave | 1 | 2.6 s | **1.9 s** | 29 % |
| Lord Emperor | comando | Force Wave | 3 | 2.6 s | **1.9 s** | 29 % |
| Lord Emperor | comando | Fire Scream | 1 | 2.4 s | **1.8 s** | 27 % |
| Lord Emperor | comando | Fire Scream | 3 | 2.4 s | **1.7 s** | 27 % |
| Lord Emperor | comando | Fire Scream | 5 | 2.4 s | **1.8 s** | 27 % |
| Lord Emperor | comando | Chaotic Diseier | 1 | 2.9 s | **2.0 s** | 31 % |
| Lord Emperor | comando | Chaotic Diseier | 3 | 3.1 s | **2.1 s** | 33 % |
| Lord Emperor | comando | Chaotic Diseier | 5 | 2.9 s | **2.0 s** | 31 % |
| Lord Emperor | fuerza-agi | Falling Slash | 1 | 112.5 s | **9.3 s** | 92 % |
| Lord Emperor | fuerza-agi | Falling Slash | 3 | 112.5 s | **9.3 s** | 92 % |
| Lord Emperor | fuerza-agi | Lunge | 1 | 98.4 s | **9.2 s** | 91 % |
| Lord Emperor | fuerza-agi | Uppercut | 1 | 103.8 s | **9.3 s** | 91 % |
| Lord Emperor | fuerza-agi | Cyclone | 1 | 98.5 s | **9.2 s** | 91 % |
| Lord Emperor | fuerza-agi | Slash | 1 | 109.7 s | **9.3 s** | 91 % |
| Lord Emperor | fuerza-agi | Force | 1 | 2.0 s | **1.7 s** | 17 % |
| Lord Emperor | fuerza-agi | Force | 3 | 2.0 s | **1.7 s** | 17 % |
| Lord Emperor | fuerza-agi | Fire Burst | 1 | 1.9 s | **1.6 s** | 16 % |
| Lord Emperor | fuerza-agi | Fire Burst | 3 | 1.9 s | **1.6 s** | 16 % |
| Lord Emperor | fuerza-agi | Fire Burst | 5 | 1.9 s | **1.6 s** | 16 % |
| Lord Emperor | fuerza-agi | Earthshake | 1 | 4.4 s | **3.1 s** | 30 % |
| Lord Emperor | fuerza-agi | Earthshake | 3 | 4.3 s | **3.0 s** | 30 % |
| Lord Emperor | fuerza-agi | Earthshake | 5 | 4.4 s | **3.1 s** | 30 % |
| Lord Emperor | fuerza-agi | Electric Spike | 1 | 2.2 s | **1.8 s** | 18 % |
| Lord Emperor | fuerza-agi | Electric Spike | 3 | 2.2 s | **1.8 s** | 18 % |
| Lord Emperor | fuerza-agi | Electric Spike | 5 | 2.2 s | **1.8 s** | 18 % |
| Lord Emperor | fuerza-agi | Force Wave | 1 | 2.0 s | **1.7 s** | 16 % |
| Lord Emperor | fuerza-agi | Force Wave | 3 | 2.0 s | **1.7 s** | 16 % |
| Lord Emperor | fuerza-agi | Fire Scream | 1 | 1.9 s | **1.6 s** | 15 % |
| Lord Emperor | fuerza-agi | Fire Scream | 3 | 1.9 s | **1.6 s** | 15 % |
| Lord Emperor | fuerza-agi | Fire Scream | 5 | 1.8 s | **1.6 s** | 15 % |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 1 | 2.3 s | **1.9 s** | 18 % |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 3 | 2.2 s | **1.8 s** | 18 % |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 5 | 2.2 s | **1.8 s** | 18 % |


## Segundos por skill y por distancia

`Seg/uso` sale del modelo de animación del cliente: `golpes de animación / (25 × velocidad de
reproducción)`, con el enfriamiento de la skill y el mínimo del anti-cheat como pisos.

| Clase | Arquetipo | Skill | Dist | Impactos/uso | Daño/uso | Usos para matar | Seg/uso | **Segundos** |
|---|---|---|---|---|---|---|---|---|
| Blade Master | fuerza | Falling Slash | 1 | 0.96 | 108 | 158.1 | 0.61 | **96.5** |
| Blade Master | fuerza | Falling Slash | 3 | 0.96 | 108 | 157.8 | 0.61 | **96.3** |
| Blade Master | fuerza | Lunge | 1 | 0.96 | 108 | 157.5 | 0.53 | **84.1** |
| Blade Master | fuerza | Uppercut | 1 | 0.96 | 107 | 158.2 | 0.57 | **89.6** |
| Blade Master | fuerza | Cyclone | 1 | 0.96 | 108 | 158.0 | 0.53 | **84.4** |
| Blade Master | fuerza | Slash | 1 | 0.96 | 108 | 157.9 | 0.60 | **95.2** |
| Blade Master | fuerza | Twisting Slash | 1 | 0.96 | 383 | 44.4 | 1.12 | **49.7** |
| Blade Master | fuerza | Rageful Blow | 1 | 0.94 | 543 | 31.3 | 1.16 | **36.3** |
| Blade Master | fuerza | Rageful Blow | 3 | 0.96 | 544 | 31.3 | 1.16 | **36.2** |
| Blade Master | fuerza | Death Stab | 1 | 0.96 | 224 | 76.0 | 0.59 | **44.8** |
| Blade Master | fuerza | Crescent Moon Slash | 1 | 0.96 | 151 | 112.8 | 0.53 | **60.2** |
| Blade Master | fuerza | Crescent Moon Slash | 3 | 0.96 | 151 | 112.6 | 0.53 | **60.1** |
| Blade Master | fuerza | Impale | 1 | 0.96 | 194 | 87.5 | 0.69 | **60.1** |
| Blade Master | fuerza | Impale | 3 | 0.96 | 194 | 87.6 | 0.69 | **60.1** |
| Blade Master | fuerza | Fire Breath | 1 | 0.96 | 151 | 112.3 | 0.53 | **60.0** |
| Blade Master | fuerza | Fire Breath | 3 | 0.96 | 151 | 112.6 | 0.53 | **60.1** |
| Blade Master | fuerza | Strike of Destruction | 1 | 0.98 | 429 | 39.6 | 1.47 | **58.1** |
| Blade Master | fuerza | Strike of Destruction | 3 | 0.98 | 426 | 39.9 | 1.47 | **58.5** |
| Blade Master | fuerza | Strike of Destruction | 5 | 0.95 | 422 | 40.3 | 1.47 | **59.1** |
| Blade Master | energia | Falling Slash | 1 | 0.96 | 173 | 98.5 | 0.61 | **60.1** |
| Blade Master | energia | Falling Slash | 3 | 0.95 | 172 | 98.8 | 0.61 | **60.3** |
| Blade Master | energia | Lunge | 1 | 0.96 | 173 | 98.4 | 0.53 | **52.5** |
| Blade Master | energia | Uppercut | 1 | 0.96 | 172 | 98.6 | 0.57 | **55.8** |
| Blade Master | energia | Cyclone | 1 | 0.96 | 173 | 98.5 | 0.53 | **52.6** |
| Blade Master | energia | Slash | 1 | 0.96 | 172 | 98.6 | 0.60 | **59.5** |
| Blade Master | energia | Twisting Slash | 1 | 0.97 | 629 | 27.0 | 1.12 | **30.3** |
| Blade Master | energia | Rageful Blow | 1 | 0.91 | 852 | 20.0 | 1.16 | **23.1** |
| Blade Master | energia | Rageful Blow | 3 | 0.95 | 875 | 19.4 | 1.16 | **22.5** |
| Blade Master | energia | Death Stab | 1 | 0.96 | 362 | 46.9 | 0.59 | **27.7** |
| Blade Master | energia | Crescent Moon Slash | 1 | 0.96 | 246 | 69.1 | 0.53 | **36.9** |
| Blade Master | energia | Crescent Moon Slash | 3 | 0.95 | 245 | 69.3 | 0.53 | **37.0** |
| Blade Master | energia | Impale | 1 | 0.96 | 312 | 54.5 | 0.69 | **37.4** |
| Blade Master | energia | Impale | 3 | 0.96 | 312 | 54.5 | 0.69 | **37.4** |
| Blade Master | energia | Fire Breath | 1 | 0.96 | 244 | 69.7 | 0.53 | **37.2** |
| Blade Master | energia | Fire Breath | 3 | 0.96 | 243 | 69.9 | 0.53 | **37.3** |
| Blade Master | energia | Strike of Destruction | 1 | 0.94 | 678 | 25.1 | 1.47 | **36.8** |
| Blade Master | energia | Strike of Destruction | 3 | 0.92 | 656 | 25.9 | 1.47 | **38.0** |
| Blade Master | energia | Strike of Destruction | 5 | 0.93 | 661 | 25.7 | 1.47 | **37.7** |
| Blade Master | fuerza-agi | Falling Slash | 1 | 0.98 | 83 | 203.6 | 0.52 | **106.3** |
| Blade Master | fuerza-agi | Falling Slash | 3 | 0.98 | 84 | 203.4 | 0.52 | **106.2** |
| Blade Master | fuerza-agi | Lunge | 1 | 0.98 | 84 | 203.5 | 0.46 | **92.9** |
| Blade Master | fuerza-agi | Uppercut | 1 | 0.98 | 84 | 203.1 | 0.48 | **97.6** |
| Blade Master | fuerza-agi | Cyclone | 1 | 0.98 | 84 | 203.2 | 0.46 | **92.8** |
| Blade Master | fuerza-agi | Slash | 1 | 0.98 | 84 | 203.1 | 0.51 | **102.8** |
| Blade Master | fuerza-agi | Twisting Slash | 1 | 0.99 | 300 | 56.6 | 0.94 | **53.2** |
| Blade Master | fuerza-agi | Rageful Blow | 1 | 0.94 | 422 | 40.3 | 1.16 | **46.7** |
| Blade Master | fuerza-agi | Rageful Blow | 3 | 0.98 | 431 | 39.4 | 1.16 | **45.6** |
| Blade Master | fuerza-agi | Death Stab | 1 | 0.98 | 175 | 96.9 | 0.50 | **48.2** |
| Blade Master | fuerza-agi | Crescent Moon Slash | 1 | 0.98 | 119 | 142.5 | 0.46 | **65.1** |
| Blade Master | fuerza-agi | Crescent Moon Slash | 3 | 0.98 | 119 | 142.6 | 0.46 | **65.1** |
| Blade Master | fuerza-agi | Impale | 1 | 0.98 | 151 | 112.3 | 0.59 | **66.0** |
| Blade Master | fuerza-agi | Impale | 3 | 0.98 | 151 | 112.4 | 0.59 | **66.0** |
| Blade Master | fuerza-agi | Fire Breath | 1 | 0.98 | 118 | 143.9 | 0.46 | **65.7** |
| Blade Master | fuerza-agi | Fire Breath | 3 | 0.98 | 118 | 143.5 | 0.46 | **65.5** |
| Blade Master | fuerza-agi | Strike of Destruction | 1 | 0.98 | 335 | 50.7 | 1.47 | **74.3** |
| Blade Master | fuerza-agi | Strike of Destruction | 3 | 1.00 | 345 | 49.3 | 1.47 | **72.3** |
| Blade Master | fuerza-agi | Strike of Destruction | 5 | 0.98 | 336 | 50.6 | 1.47 | **74.2** |
| Grand Master | energia | Poison | 1 | 0.94 | 143 | 119.3 | 0.50 | **60.1** |
| Grand Master | energia | Poison | 3 | 0.94 | 143 | 118.9 | 0.50 | **59.9** |
| Grand Master | energia | Poison | 5 | 0.94 | 143 | 119.2 | 0.50 | **60.0** |
| Grand Master | energia | Meteorite | 1 | 0.95 | 143 | 118.5 | 0.50 | **59.7** |
| Grand Master | energia | Meteorite | 3 | 0.94 | 143 | 118.5 | 0.50 | **59.7** |
| Grand Master | energia | Meteorite | 5 | 0.94 | 143 | 119.0 | 0.50 | **59.9** |
| Grand Master | energia | Lightning | 1 | 0.94 | 142 | 119.6 | 0.50 | **60.3** |
| Grand Master | energia | Lightning | 3 | 0.94 | 142 | 119.4 | 0.50 | **60.1** |
| Grand Master | energia | Lightning | 5 | 0.94 | 142 | 119.8 | 0.50 | **60.3** |
| Grand Master | energia | Fire Ball | 1 | 0.94 | 142 | 119.8 | 0.50 | **60.4** |
| Grand Master | energia | Fire Ball | 3 | 0.95 | 144 | 118.4 | 0.50 | **59.6** |
| Grand Master | energia | Fire Ball | 5 | 0.94 | 142 | 119.3 | 0.50 | **60.1** |
| Grand Master | energia | Flame | 1 | 1.88 | 140 | 121.7 | 0.50 | **61.3** |
| Grand Master | energia | Flame | 3 | 1.90 | 141 | 120.1 | 0.50 | **60.5** |
| Grand Master | energia | Flame | 5 | 1.87 | 137 | 124.0 | 0.50 | **62.5** |
| Grand Master | energia | Ice | 1 | 0.94 | 143 | 119.0 | 0.50 | **60.0** |
| Grand Master | energia | Ice | 3 | 0.94 | 143 | 119.0 | 0.50 | **60.0** |
| Grand Master | energia | Ice | 5 | 0.94 | 143 | 119.0 | 0.50 | **59.9** |
| Grand Master | energia | Twister | 1 | 1.87 | 139 | 122.5 | 0.50 | **61.7** |
| Grand Master | energia | Twister | 3 | 1.85 | 137 | 124.4 | 0.50 | **62.7** |
| Grand Master | energia | Twister | 5 | 1.94 | 146 | 116.7 | 0.50 | **58.8** |
| Grand Master | energia | Evil Spirit | 1 | 1.89 | 139 | 122.5 | 0.50 | **61.7** |
| Grand Master | energia | Evil Spirit | 3 | 1.94 | 143 | 118.6 | 0.50 | **59.8** |
| Grand Master | energia | Evil Spirit | 5 | 1.90 | 140 | 121.6 | 0.50 | **61.3** |
| Grand Master | energia | Hellfire | 1 | 0.93 | 309 | 55.0 | 1.05 | **57.7** |
| Grand Master | energia | Hellfire | 3 | 0.99 | 337 | 50.5 | 1.05 | **53.0** |
| Grand Master | energia | Power Wave | 1 | 0.95 | 143 | 118.8 | 0.50 | **59.8** |
| Grand Master | energia | Power Wave | 3 | 0.94 | 143 | 119.1 | 0.50 | **60.0** |
| Grand Master | energia | Power Wave | 5 | 0.95 | 143 | 118.8 | 0.50 | **59.9** |
| Grand Master | energia | Aqua Beam | 1 | 0.93 | 242 | 70.2 | 0.89 | **62.2** |
| Grand Master | energia | Aqua Beam | 3 | 0.94 | 245 | 69.5 | 0.89 | **61.6** |
| Grand Master | energia | Aqua Beam | 5 | 0.95 | 243 | 70.0 | 0.89 | **62.0** |
| Grand Master | energia | Cometfall | 1 | 0.95 | 285 | 59.6 | 0.50 | **30.0** |
| Grand Master | energia | Cometfall | 3 | 0.90 | 267 | 63.7 | 0.50 | **32.1** |
| Grand Master | energia | Inferno | 1 | 0.95 | 194 | 87.4 | 0.66 | **57.8** |
| Grand Master | energia | Inferno | 3 | 0.96 | 194 | 87.6 | 0.66 | **57.9** |
| Grand Master | energia | Energy Ball | 1 | 0.94 | 143 | 119.0 | 0.50 | **59.9** |
| Grand Master | energia | Energy Ball | 3 | 0.95 | 143 | 118.8 | 0.50 | **59.9** |
| Grand Master | energia | Energy Ball | 5 | 0.95 | 143 | 118.8 | 0.50 | **59.8** |
| Grand Master | energia | Decay | 1 | 0.93 | 198 | 86.1 | 0.50 | **43.4** |
| Grand Master | energia | Decay | 3 | 0.97 | 203 | 83.8 | 0.50 | **42.2** |
| Grand Master | energia | Decay | 5 | 0.97 | 209 | 81.4 | 0.50 | **41.0** |
| Grand Master | energia | Ice Storm | 1 | 0.97 | 169 | 100.4 | 0.50 | **50.6** |
| Grand Master | energia | Ice Storm | 3 | 0.96 | 161 | 105.9 | 0.50 | **53.3** |
| Grand Master | energia | Ice Storm | 5 | 0.96 | 167 | 101.6 | 0.50 | **51.2** |
| Grand Master | energia | Nova | 1 | 0.95 | 143 | 119.2 | 0.50 | **60.0** |
| Grand Master | energia | Nova | 3 | 0.95 | 143 | 119.0 | 0.50 | **59.9** |
| Grand Master | energia | Nova | 5 | 0.95 | 143 | 118.9 | 0.50 | **59.9** |
| Grand Master | energia | Lance | 1 | 0.94 | 142 | 119.3 | 0.50 | **60.1** |
| Grand Master | energia | Lance | 3 | 0.94 | 143 | 119.2 | 0.50 | **60.1** |
| Grand Master | energia | Lance | 5 | 0.94 | 143 | 119.2 | 0.50 | **60.1** |
| Grand Master | energia-agi | Poison | 1 | 0.98 | 100 | 169.9 | 0.37 | **62.0** |
| Grand Master | energia-agi | Poison | 3 | 0.98 | 100 | 169.6 | 0.37 | **61.9** |
| Grand Master | energia-agi | Poison | 5 | 0.98 | 100 | 169.8 | 0.37 | **62.0** |
| Grand Master | energia-agi | Meteorite | 1 | 0.98 | 101 | 168.8 | 0.37 | **61.6** |
| Grand Master | energia-agi | Meteorite | 3 | 0.98 | 101 | 168.5 | 0.37 | **61.5** |
| Grand Master | energia-agi | Meteorite | 5 | 0.98 | 101 | 168.5 | 0.37 | **61.5** |
| Grand Master | energia-agi | Lightning | 1 | 0.98 | 100 | 169.7 | 0.37 | **61.9** |
| Grand Master | energia-agi | Lightning | 3 | 0.98 | 100 | 169.8 | 0.37 | **62.0** |
| Grand Master | energia-agi | Lightning | 5 | 0.98 | 100 | 170.0 | 0.37 | **62.0** |
| Grand Master | energia-agi | Fire Ball | 1 | 0.98 | 100 | 169.5 | 0.37 | **61.9** |
| Grand Master | energia-agi | Fire Ball | 3 | 0.98 | 100 | 169.8 | 0.37 | **62.0** |
| Grand Master | energia-agi | Fire Ball | 5 | 0.98 | 100 | 169.9 | 0.37 | **62.0** |
| Grand Master | energia-agi | Flame | 1 | 1.96 | 98 | 173.6 | 0.37 | **63.4** |
| Grand Master | energia-agi | Flame | 3 | 1.96 | 98 | 173.3 | 0.37 | **63.3** |
| Grand Master | energia-agi | Flame | 5 | 1.93 | 96 | 176.6 | 0.37 | **64.5** |
| Grand Master | energia-agi | Ice | 1 | 0.98 | 100 | 169.7 | 0.37 | **62.0** |
| Grand Master | energia-agi | Ice | 3 | 0.98 | 100 | 169.5 | 0.37 | **61.9** |
| Grand Master | energia-agi | Ice | 5 | 0.98 | 100 | 169.6 | 0.37 | **61.9** |
| Grand Master | energia-agi | Twister | 1 | 1.95 | 100 | 170.8 | 0.37 | **62.4** |
| Grand Master | energia-agi | Twister | 3 | 1.94 | 98 | 173.8 | 0.37 | **63.4** |
| Grand Master | energia-agi | Twister | 5 | 1.93 | 98 | 174.1 | 0.37 | **63.6** |
| Grand Master | energia-agi | Evil Spirit | 1 | 1.97 | 100 | 169.7 | 0.37 | **62.0** |
| Grand Master | energia-agi | Evil Spirit | 3 | 1.94 | 98 | 173.7 | 0.37 | **63.4** |
| Grand Master | energia-agi | Evil Spirit | 5 | 1.95 | 99 | 171.5 | 0.37 | **62.6** |
| Grand Master | energia-agi | Hellfire | 1 | 0.99 | 232 | 73.4 | 0.80 | **58.7** |
| Grand Master | energia-agi | Hellfire | 3 | 0.96 | 225 | 75.7 | 0.80 | **60.6** |
| Grand Master | energia-agi | Power Wave | 1 | 0.98 | 100 | 169.5 | 0.37 | **61.9** |
| Grand Master | energia-agi | Power Wave | 3 | 0.98 | 101 | 169.1 | 0.37 | **61.7** |
| Grand Master | energia-agi | Power Wave | 5 | 0.98 | 100 | 169.3 | 0.37 | **61.8** |
| Grand Master | energia-agi | Aqua Beam | 1 | 0.99 | 178 | 95.5 | 0.65 | **62.1** |
| Grand Master | energia-agi | Aqua Beam | 3 | 1.00 | 182 | 93.6 | 0.65 | **60.8** |
| Grand Master | energia-agi | Aqua Beam | 5 | 0.99 | 177 | 96.0 | 0.65 | **62.4** |
| Grand Master | energia-agi | Cometfall | 1 | 0.98 | 203 | 83.7 | 0.37 | **30.6** |
| Grand Master | energia-agi | Cometfall | 3 | 0.99 | 204 | 83.3 | 0.37 | **30.4** |
| Grand Master | energia-agi | Inferno | 1 | 0.96 | 136 | 124.8 | 0.52 | **64.9** |
| Grand Master | energia-agi | Inferno | 3 | 0.97 | 140 | 121.4 | 0.52 | **63.1** |
| Grand Master | energia-agi | Energy Ball | 1 | 0.98 | 100 | 169.9 | 0.37 | **62.0** |
| Grand Master | energia-agi | Energy Ball | 3 | 0.98 | 100 | 170.3 | 0.37 | **62.2** |
| Grand Master | energia-agi | Energy Ball | 5 | 0.98 | 100 | 169.9 | 0.37 | **62.0** |
| Grand Master | energia-agi | Decay | 1 | 0.98 | 147 | 115.9 | 0.37 | **42.3** |
| Grand Master | energia-agi | Decay | 3 | 0.99 | 147 | 115.9 | 0.37 | **42.3** |
| Grand Master | energia-agi | Decay | 5 | 0.97 | 145 | 117.4 | 0.37 | **42.9** |
| Grand Master | energia-agi | Ice Storm | 1 | 0.98 | 119 | 143.1 | 0.37 | **52.2** |
| Grand Master | energia-agi | Ice Storm | 3 | 0.96 | 115 | 147.4 | 0.37 | **53.8** |
| Grand Master | energia-agi | Ice Storm | 5 | 1.00 | 119 | 142.3 | 0.37 | **52.0** |
| Grand Master | energia-agi | Nova | 1 | 0.98 | 103 | 165.2 | 0.37 | **60.3** |
| Grand Master | energia-agi | Nova | 3 | 0.98 | 103 | 165.6 | 0.37 | **60.5** |
| Grand Master | energia-agi | Nova | 5 | 0.98 | 103 | 165.5 | 0.37 | **60.4** |
| Grand Master | energia-agi | Lance | 1 | 0.98 | 103 | 165.3 | 0.37 | **60.3** |
| Grand Master | energia-agi | Lance | 3 | 0.98 | 103 | 165.2 | 0.37 | **60.3** |
| Grand Master | energia-agi | Lance | 5 | 0.98 | 103 | 165.0 | 0.37 | **60.2** |
| Grand Master | mixta | Poison | 1 | 0.97 | 99 | 171.4 | 0.38 | **64.8** |
| Grand Master | mixta | Poison | 3 | 0.97 | 99 | 170.9 | 0.38 | **64.7** |
| Grand Master | mixta | Poison | 5 | 0.97 | 100 | 170.8 | 0.38 | **64.6** |
| Grand Master | mixta | Meteorite | 1 | 0.97 | 100 | 169.8 | 0.38 | **64.2** |
| Grand Master | mixta | Meteorite | 3 | 0.97 | 100 | 170.3 | 0.38 | **64.4** |
| Grand Master | mixta | Meteorite | 5 | 0.97 | 100 | 169.6 | 0.38 | **64.2** |
| Grand Master | mixta | Lightning | 1 | 0.97 | 99 | 170.9 | 0.38 | **64.7** |
| Grand Master | mixta | Lightning | 3 | 0.97 | 99 | 170.9 | 0.38 | **64.7** |
| Grand Master | mixta | Lightning | 5 | 0.97 | 100 | 170.8 | 0.38 | **64.6** |
| Grand Master | mixta | Fire Ball | 1 | 0.97 | 99 | 171.5 | 0.38 | **64.9** |
| Grand Master | mixta | Fire Ball | 3 | 0.97 | 99 | 171.4 | 0.38 | **64.9** |
| Grand Master | mixta | Fire Ball | 5 | 0.97 | 99 | 171.3 | 0.38 | **64.8** |
| Grand Master | mixta | Flame | 1 | 1.93 | 97 | 175.1 | 0.38 | **66.2** |
| Grand Master | mixta | Flame | 3 | 1.94 | 98 | 174.2 | 0.38 | **65.9** |
| Grand Master | mixta | Flame | 5 | 1.96 | 98 | 173.6 | 0.38 | **65.7** |
| Grand Master | mixta | Ice | 1 | 0.97 | 99 | 171.0 | 0.38 | **64.7** |
| Grand Master | mixta | Ice | 3 | 0.97 | 99 | 170.9 | 0.38 | **64.7** |
| Grand Master | mixta | Ice | 5 | 0.97 | 100 | 170.7 | 0.38 | **64.6** |
| Grand Master | mixta | Twister | 1 | 1.91 | 97 | 174.8 | 0.38 | **66.1** |
| Grand Master | mixta | Twister | 3 | 1.96 | 101 | 169.1 | 0.38 | **64.0** |
| Grand Master | mixta | Twister | 5 | 1.91 | 97 | 175.3 | 0.38 | **66.3** |
| Grand Master | mixta | Evil Spirit | 1 | 1.93 | 99 | 172.1 | 0.38 | **65.1** |
| Grand Master | mixta | Evil Spirit | 3 | 1.95 | 99 | 172.0 | 0.38 | **65.1** |
| Grand Master | mixta | Evil Spirit | 5 | 1.92 | 97 | 174.8 | 0.38 | **66.1** |
| Grand Master | mixta | Hellfire | 1 | 0.98 | 229 | 74.2 | 0.80 | **59.3** |
| Grand Master | mixta | Hellfire | 3 | 0.98 | 229 | 74.4 | 0.80 | **59.5** |
| Grand Master | mixta | Power Wave | 1 | 0.97 | 100 | 170.7 | 0.38 | **64.6** |
| Grand Master | mixta | Power Wave | 3 | 0.97 | 100 | 170.4 | 0.38 | **64.5** |
| Grand Master | mixta | Power Wave | 5 | 0.97 | 100 | 170.3 | 0.38 | **64.4** |
| Grand Master | mixta | Aqua Beam | 1 | 0.97 | 177 | 96.2 | 0.65 | **62.5** |
| Grand Master | mixta | Aqua Beam | 3 | 0.96 | 175 | 97.4 | 0.65 | **63.3** |
| Grand Master | mixta | Aqua Beam | 5 | 0.97 | 176 | 96.6 | 0.65 | **62.8** |
| Grand Master | mixta | Cometfall | 1 | 0.95 | 201 | 84.8 | 0.38 | **32.1** |
| Grand Master | mixta | Cometfall | 3 | 0.98 | 204 | 83.2 | 0.38 | **31.5** |
| Grand Master | mixta | Inferno | 1 | 0.95 | 135 | 126.0 | 0.52 | **65.5** |
| Grand Master | mixta | Inferno | 3 | 0.97 | 138 | 123.1 | 0.52 | **64.0** |
| Grand Master | mixta | Energy Ball | 1 | 0.97 | 99 | 171.4 | 0.38 | **64.8** |
| Grand Master | mixta | Energy Ball | 3 | 0.97 | 99 | 171.1 | 0.38 | **64.7** |
| Grand Master | mixta | Energy Ball | 5 | 0.97 | 99 | 171.5 | 0.38 | **64.9** |
| Grand Master | mixta | Decay | 1 | 0.96 | 142 | 119.7 | 0.38 | **45.3** |
| Grand Master | mixta | Decay | 3 | 1.00 | 149 | 114.1 | 0.38 | **43.2** |
| Grand Master | mixta | Decay | 5 | 0.97 | 142 | 119.7 | 0.38 | **45.3** |
| Grand Master | mixta | Ice Storm | 1 | 0.97 | 114 | 148.6 | 0.38 | **56.2** |
| Grand Master | mixta | Ice Storm | 3 | 0.97 | 114 | 148.9 | 0.38 | **56.3** |
| Grand Master | mixta | Ice Storm | 5 | 0.96 | 114 | 148.9 | 0.38 | **56.3** |
| Grand Master | mixta | Nova | 1 | 0.97 | 102 | 166.8 | 0.38 | **63.1** |
| Grand Master | mixta | Nova | 3 | 0.97 | 102 | 166.6 | 0.38 | **63.0** |
| Grand Master | mixta | Nova | 5 | 0.97 | 102 | 166.3 | 0.38 | **62.9** |
| Grand Master | mixta | Lance | 1 | 0.97 | 102 | 166.7 | 0.38 | **63.1** |
| Grand Master | mixta | Lance | 3 | 0.97 | 102 | 166.4 | 0.38 | **62.9** |
| Grand Master | mixta | Lance | 5 | 0.97 | 102 | 166.8 | 0.38 | **63.1** |
| High Elf | arqueria | Triple Shot | 1 | 3.93 | 299 | 56.8 | 0.40 | **22.5** |
| High Elf | arqueria | Triple Shot | 3 | 1.98 | 151 | 112.5 | 0.40 | **44.6** |
| High Elf | arqueria | Triple Shot | 5 | 1.98 | 151 | 112.9 | 0.40 | **44.8** |
| High Elf | arqueria | Ice Arrow | 1 | 0.98 | 3,401 | 5.0 | 8.00 | **40.0** |
| High Elf | arqueria | Ice Arrow | 3 | 0.98 | 3,404 | 5.0 | 8.00 | **40.0** |
| High Elf | arqueria | Ice Arrow | 5 | 0.98 | 3,400 | 5.0 | 8.00 | **40.0** |
| High Elf | arqueria | Penetration | 1 | 1.00 | 169 | 100.6 | 0.40 | **39.9** |
| High Elf | arqueria | Penetration | 3 | 1.00 | 169 | 100.6 | 0.40 | **39.9** |
| High Elf | arqueria | Penetration | 5 | 0.99 | 169 | 100.6 | 0.40 | **39.9** |
| High Elf | arqueria | Multi-Shot | 1 | 5.94 | 694 | 24.5 | 0.33 | **8.0** |
| High Elf | arqueria | Multi-Shot | 3 | 1.95 | 226 | 75.3 | 0.33 | **24.7** |
| High Elf | arqueria-agi | Triple Shot | 1 | 3.96 | 328 | 51.9 | 0.36 | **18.8** |
| High Elf | arqueria-agi | Triple Shot | 3 | 1.96 | 164 | 103.4 | 0.36 | **37.5** |
| High Elf | arqueria-agi | Triple Shot | 5 | 1.98 | 164 | 103.7 | 0.36 | **37.6** |
| High Elf | arqueria-agi | Ice Arrow | 1 | 0.99 | 3,694 | 4.6 | 8.00 | **36.8** |
| High Elf | arqueria-agi | Ice Arrow | 3 | 0.99 | 3,699 | 4.6 | 8.00 | **36.8** |
| High Elf | arqueria-agi | Ice Arrow | 5 | 0.99 | 3,698 | 4.6 | 8.00 | **36.8** |
| High Elf | arqueria-agi | Penetration | 1 | 0.99 | 181 | 93.8 | 0.36 | **34.0** |
| High Elf | arqueria-agi | Penetration | 3 | 0.98 | 179 | 95.0 | 0.36 | **34.4** |
| High Elf | arqueria-agi | Penetration | 5 | 0.97 | 179 | 95.1 | 0.36 | **34.5** |
| High Elf | arqueria-agi | Multi-Shot | 1 | 5.92 | 757 | 22.5 | 0.31 | **6.9** |
| High Elf | arqueria-agi | Multi-Shot | 3 | 1.97 | 254 | 66.9 | 0.31 | **20.6** |
| Lord Emperor | fuerza | Falling Slash | 1 | 0.96 | 89 | 191.1 | 0.61 | **116.6** |
| Lord Emperor | fuerza | Falling Slash | 3 | 0.96 | 89 | 191.0 | 0.61 | **116.6** |
| Lord Emperor | fuerza | Lunge | 1 | 0.96 | 89 | 190.9 | 0.53 | **101.9** |
| Lord Emperor | fuerza | Uppercut | 1 | 0.96 | 89 | 191.1 | 0.57 | **108.2** |
| Lord Emperor | fuerza | Cyclone | 1 | 0.96 | 89 | 190.5 | 0.53 | **101.7** |
| Lord Emperor | fuerza | Slash | 1 | 0.96 | 89 | 190.9 | 0.60 | **115.1** |
| Lord Emperor | fuerza | Force | 1 | 0.96 | 4,736 | 3.6 | 0.59 | **2.1** |
| Lord Emperor | fuerza | Force | 3 | 0.96 | 4,729 | 3.6 | 0.59 | **2.1** |
| Lord Emperor | fuerza | Fire Burst | 1 | 0.96 | 5,071 | 3.4 | 0.59 | **2.0** |
| Lord Emperor | fuerza | Fire Burst | 3 | 0.96 | 5,064 | 3.4 | 0.59 | **2.0** |
| Lord Emperor | fuerza | Fire Burst | 5 | 0.96 | 5,069 | 3.4 | 0.59 | **2.0** |
| Lord Emperor | fuerza | Earthshake | 1 | 0.96 | 6,746 | 2.5 | 1.47 | **3.7** |
| Lord Emperor | fuerza | Earthshake | 3 | 0.98 | 6,872 | 2.5 | 1.47 | **3.6** |
| Lord Emperor | fuerza | Earthshake | 5 | 0.98 | 6,900 | 2.5 | 1.47 | **3.6** |
| Lord Emperor | fuerza | Electric Spike | 1 | 0.95 | 5,445 | 3.1 | 0.85 | **2.6** |
| Lord Emperor | fuerza | Electric Spike | 3 | 0.91 | 5,246 | 3.2 | 0.85 | **2.7** |
| Lord Emperor | fuerza | Electric Spike | 5 | 0.98 | 5,582 | 3.0 | 0.85 | **2.6** |
| Lord Emperor | fuerza | Force Wave | 1 | 0.96 | 4,893 | 3.5 | 0.59 | **2.1** |
| Lord Emperor | fuerza | Force Wave | 3 | 0.96 | 4,886 | 3.5 | 0.59 | **2.1** |
| Lord Emperor | fuerza | Fire Scream | 1 | 0.96 | 5,208 | 3.3 | 0.59 | **1.9** |
| Lord Emperor | fuerza | Fire Scream | 3 | 0.98 | 5,283 | 3.2 | 0.59 | **1.9** |
| Lord Emperor | fuerza | Fire Scream | 5 | 0.98 | 5,275 | 3.2 | 0.59 | **1.9** |
| Lord Emperor | fuerza | Chaotic Diseier | 1 | 0.97 | 4,257 | 4.0 | 0.59 | **2.4** |
| Lord Emperor | fuerza | Chaotic Diseier | 3 | 0.96 | 4,223 | 4.0 | 0.59 | **2.4** |
| Lord Emperor | fuerza | Chaotic Diseier | 5 | 0.96 | 4,267 | 4.0 | 0.59 | **2.4** |
| Lord Emperor | comando | Falling Slash | 1 | 0.96 | 71 | 239.3 | 0.61 | **146.0** |
| Lord Emperor | comando | Falling Slash | 3 | 0.96 | 71 | 238.9 | 0.61 | **145.8** |
| Lord Emperor | comando | Lunge | 1 | 0.96 | 71 | 238.4 | 0.53 | **127.3** |
| Lord Emperor | comando | Uppercut | 1 | 0.96 | 71 | 238.7 | 0.57 | **135.2** |
| Lord Emperor | comando | Cyclone | 1 | 0.96 | 71 | 238.8 | 0.53 | **127.5** |
| Lord Emperor | comando | Slash | 1 | 0.96 | 71 | 239.6 | 0.60 | **144.4** |
| Lord Emperor | comando | Force | 1 | 0.96 | 3,694 | 4.6 | 0.59 | **2.7** |
| Lord Emperor | comando | Force | 3 | 0.96 | 3,705 | 4.6 | 0.59 | **2.7** |
| Lord Emperor | comando | Fire Burst | 1 | 0.96 | 4,029 | 4.2 | 0.59 | **2.5** |
| Lord Emperor | comando | Fire Burst | 3 | 0.96 | 4,038 | 4.2 | 0.59 | **2.5** |
| Lord Emperor | comando | Fire Burst | 5 | 0.96 | 4,032 | 4.2 | 0.59 | **2.5** |
| Lord Emperor | comando | Earthshake | 1 | 0.93 | 6,165 | 2.8 | 1.47 | **4.0** |
| Lord Emperor | comando | Earthshake | 3 | 0.94 | 6,253 | 2.7 | 1.47 | **4.0** |
| Lord Emperor | comando | Earthshake | 5 | 0.97 | 6,439 | 2.6 | 1.47 | **3.9** |
| Lord Emperor | comando | Electric Spike | 1 | 0.92 | 4,962 | 3.4 | 0.85 | **2.9** |
| Lord Emperor | comando | Electric Spike | 3 | 0.96 | 5,153 | 3.3 | 0.85 | **2.8** |
| Lord Emperor | comando | Electric Spike | 5 | 0.98 | 5,281 | 3.2 | 0.85 | **2.7** |
| Lord Emperor | comando | Force Wave | 1 | 0.96 | 3,850 | 4.4 | 0.59 | **2.6** |
| Lord Emperor | comando | Force Wave | 3 | 0.96 | 3,845 | 4.4 | 0.59 | **2.6** |
| Lord Emperor | comando | Fire Scream | 1 | 0.96 | 4,128 | 4.1 | 0.59 | **2.4** |
| Lord Emperor | comando | Fire Scream | 3 | 0.97 | 4,188 | 4.1 | 0.59 | **2.4** |
| Lord Emperor | comando | Fire Scream | 5 | 0.96 | 4,154 | 4.1 | 0.59 | **2.4** |
| Lord Emperor | comando | Chaotic Diseier | 1 | 0.96 | 3,445 | 4.9 | 0.59 | **2.9** |
| Lord Emperor | comando | Chaotic Diseier | 3 | 0.89 | 3,211 | 5.3 | 0.59 | **3.1** |
| Lord Emperor | comando | Chaotic Diseier | 5 | 0.97 | 3,500 | 4.9 | 0.59 | **2.9** |
| Lord Emperor | fuerza-agi | Falling Slash | 1 | 0.98 | 82 | 207.8 | 0.54 | **112.5** |
| Lord Emperor | fuerza-agi | Falling Slash | 3 | 0.98 | 82 | 207.8 | 0.54 | **112.5** |
| Lord Emperor | fuerza-agi | Lunge | 1 | 0.98 | 82 | 207.6 | 0.47 | **98.4** |
| Lord Emperor | fuerza-agi | Uppercut | 1 | 0.98 | 82 | 208.0 | 0.50 | **103.8** |
| Lord Emperor | fuerza-agi | Cyclone | 1 | 0.98 | 82 | 207.9 | 0.47 | **98.5** |
| Lord Emperor | fuerza-agi | Slash | 1 | 0.98 | 82 | 207.9 | 0.53 | **109.7** |
| Lord Emperor | fuerza-agi | Force | 1 | 0.98 | 4,316 | 3.9 | 0.52 | **2.0** |
| Lord Emperor | fuerza-agi | Force | 3 | 0.98 | 4,309 | 3.9 | 0.52 | **2.0** |
| Lord Emperor | fuerza-agi | Fire Burst | 1 | 0.98 | 4,638 | 3.7 | 0.52 | **1.9** |
| Lord Emperor | fuerza-agi | Fire Burst | 3 | 0.98 | 4,645 | 3.7 | 0.52 | **1.9** |
| Lord Emperor | fuerza-agi | Fire Burst | 5 | 0.98 | 4,651 | 3.7 | 0.52 | **1.9** |
| Lord Emperor | fuerza-agi | Earthshake | 1 | 0.97 | 5,614 | 3.0 | 1.47 | **4.4** |
| Lord Emperor | fuerza-agi | Earthshake | 3 | 0.99 | 5,756 | 3.0 | 1.47 | **4.3** |
| Lord Emperor | fuerza-agi | Earthshake | 5 | 0.99 | 5,710 | 3.0 | 1.47 | **4.4** |
| Lord Emperor | fuerza-agi | Electric Spike | 1 | 0.99 | 5,043 | 3.4 | 0.65 | **2.2** |
| Lord Emperor | fuerza-agi | Electric Spike | 3 | 1.00 | 5,087 | 3.3 | 0.65 | **2.2** |
| Lord Emperor | fuerza-agi | Electric Spike | 5 | 0.98 | 4,979 | 3.4 | 0.65 | **2.2** |
| Lord Emperor | fuerza-agi | Force Wave | 1 | 0.98 | 4,460 | 3.8 | 0.52 | **2.0** |
| Lord Emperor | fuerza-agi | Force Wave | 3 | 0.98 | 4,464 | 3.8 | 0.52 | **2.0** |
| Lord Emperor | fuerza-agi | Fire Scream | 1 | 0.98 | 4,736 | 3.6 | 0.52 | **1.9** |
| Lord Emperor | fuerza-agi | Fire Scream | 3 | 0.97 | 4,721 | 3.6 | 0.52 | **1.9** |
| Lord Emperor | fuerza-agi | Fire Scream | 5 | 0.99 | 4,789 | 3.6 | 0.52 | **1.8** |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 1 | 0.95 | 3,817 | 4.5 | 0.52 | **2.3** |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 3 | 0.97 | 3,915 | 4.3 | 0.52 | **2.2** |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 5 | 0.98 | 3,951 | 4.3 | 0.52 | **2.2** |

## Combos

Un combo son **tres teclas**, no una: el ciclo entero es lo que se cronometra, y sólo el golpe del
final cobra el `ComboBonus`. `Seg/ciclo` es la suma de las tres animaciones.

**`Completados`** es el control de la medición: son los combos que el propio servidor anunció. Si no
coincide con `Ciclos`, la secuencia no completó y el número de al lado no es el de un combo.

| Clase | Arquetipo | Combo | Dist | Completados | Ciclos | Impactos/ciclo | Daño/ciclo | Ciclos para matar | Seg/ciclo | **Segundos** |
|---|---|---|---|---|---|---|---|---|---|---|
| Blade Master | fuerza | combo -> Death Stab | 1 | 100 | 100 | 2.88 | 1,268 | 13.4 | 2.31 | **31.0** |
| Blade Master | fuerza | combo -> Rageful Blow | 1 | 100 | 100 | 2.87 | 1,450 | 11.7 | 2.35 | **27.6** |
| Blade Master | fuerza | combo -> Twisting Slash | 1 | 100 | 100 | 2.95 | 1,281 | 13.3 | 2.31 | **30.7** |
| Blade Master | energia | combo -> Death Stab | 1 | 100 | 100 | 2.83 | 1,670 | 10.2 | 2.31 | **23.5** |
| Blade Master | energia | combo -> Rageful Blow | 1 | 100 | 100 | 2.83 | 1,933 | 8.8 | 2.35 | **20.7** |
| Blade Master | energia | combo -> Twisting Slash | 1 | 100 | 100 | 2.87 | 1,714 | 9.9 | 2.31 | **22.9** |
| Blade Master | fuerza-agi | combo -> Death Stab | 1 | 100 | 100 | 2.97 | 1,141 | 14.9 | 1.94 | **29.0** |
| Blade Master | fuerza-agi | combo -> Rageful Blow | 1 | 100 | 100 | 2.96 | 1,268 | 13.4 | 2.16 | **29.0** |
| Blade Master | fuerza-agi | combo -> Twisting Slash | 1 | 100 | 100 | 2.92 | 1,119 | 15.2 | 1.94 | **29.5** |

### Los combos contra un spot de 5

Lo mismo, contra el racimo: lo que cambia entre un final y otro es a cuántos les llega el último golpe.

| Clase | Arquetipo | Combo | Alcanzados | Impactos/ciclo | Daño/ciclo | **Limpiar el spot** | Seg/monstruo |
|---|---|---|---|---|---|---|---|
| Blade Master | fuerza | combo -> Death Stab | 5 de 5 | 9.90 | 5,352 | **36.7 s** | 7.3 s |
| Blade Master | fuerza | combo -> Rageful Blow | 5 de 5 | 6.25 | 2,216 | **90.2 s** | 18.0 s |
| Blade Master | fuerza | combo -> Twisting Slash | 5 de 5 | 10.05 | 5,822 | **33.8 s** | 6.8 s |
| Blade Master | energia | combo -> Death Stab | 5 de 5 | 9.93 | 7,226 | **27.2 s** | 5.4 s |
| Blade Master | energia | combo -> Rageful Blow | 5 de 5 | 6.01 | 3,167 | **63.1 s** | 12.6 s |
| Blade Master | energia | combo -> Twisting Slash | 5 de 5 | 9.90 | 7,501 | **26.2 s** | 5.2 s |
| Blade Master | fuerza-agi | combo -> Death Stab | 5 de 5 | 10.06 | 4,750 | **34.8 s** | 7.0 s |
| Blade Master | fuerza-agi | combo -> Rageful Blow | 5 de 5 | 6.27 | 1,863 | **98.6 s** | 19.7 s |
| Blade Master | fuerza-agi | combo -> Twisting Slash | 5 de 5 | 10.06 | 5,101 | **32.4 s** | 6.5 s |

## Rendimiento de área: un spot de 5 monstruos

Lo que la tabla de arriba **no** dice: contra un solo objetivo, una skill de área rinde por uno.
Acá hay 5 monstruos en cruz alrededor de un punto a **2 casillas** del personaje —uno al centro, uno a
cada lado, uno delante y uno detrás—, y la skill apunta al del centro. La forma importa: una fila
favorece al cono y una columna favorece a la línea; el racimo le da algo que pegar a las dos.

- **Alcanzados**: a cuántos monstruos distintos del spot les llega. Eso es lo que la vuelve de área.
- **Seg/monstruo**: cuánto sale cada muerte en el spot; se compara contra los segundos de la skill
  a un solo objetivo, y ese cociente es el **rendimiento**.

| Clase | Arquetipo | Skill | Alcanzados | Impactos/uso | Daño/uso | **Limpiar el spot** | Seg/monstruo | 1 objetivo | Rendimiento |
|---|---|---|---|---|---|---|---|---|---|
| Blade Master | fuerza | Twisting Slash | 5 de 5 | 4.81 | 1,934 | **49.2 s** | 9.8 s | 49.7 s | 5,05x |
| Blade Master | fuerza | Rageful Blow | 1 de 5 | 0.97 | 550 | **178.9 s** | 35.8 s | 36.2 s | 1,01x |
| Blade Master | fuerza | Strike of Destruction | 1 de 5 | 0.97 | 424 | **293.7 s** | 58.7 s | 58.1 s | 0,99x |
| Blade Master | energia | Twisting Slash | 5 de 5 | 4.76 | 3,052 | **31.2 s** | 6.2 s | 30.3 s | 4,85x |
| Blade Master | energia | Rageful Blow | 1 de 5 | 0.96 | 890 | **110.6 s** | 22.1 s | 22.5 s | 1,02x |
| Blade Master | energia | Strike of Destruction | 1 de 5 | 0.99 | 718 | **173.6 s** | 34.7 s | 36.8 s | 1,06x |
| Blade Master | fuerza-agi | Twisting Slash | 5 de 5 | 4.90 | 1,494 | **53.5 s** | 10.7 s | 53.2 s | 4,97x |
| Blade Master | fuerza-agi | Rageful Blow | 1 de 5 | 0.99 | 431 | **228.3 s** | 45.7 s | 45.6 s | 1,00x |
| Blade Master | fuerza-agi | Strike of Destruction | 1 de 5 | 0.99 | 339 | **367.8 s** | 73.6 s | 72.3 s | 0,98x |
| Grand Master | energia | Flame | 1 de 5 | 1.87 | 137 | **313.0 s** | 62.6 s | 60.5 s | 0,97x |
| Grand Master | energia | Twister | 5 de 5 | 9.41 | 699 | **61.3 s** | 12.3 s | 58.8 s | 4,80x |
| Grand Master | energia | Evil Spirit | 5 de 5 | 9.37 | 695 | **61.6 s** | 12.3 s | 59.8 s | 4,85x |
| Grand Master | energia | Hellfire | 3 de 5 | 2.85 | 941 | **94.7 s** | 18.9 s | 53.0 s | 2,80x |
| Grand Master | energia | Aqua Beam | 5 de 5 | 4.67 | 1,223 | **61.6 s** | 12.3 s | 61.6 s | 5,00x |
| Grand Master | energia | Cometfall | 1 de 5 | 0.91 | 275 | **155.5 s** | 31.1 s | 30.0 s | 0,96x |
| Grand Master | energia | Inferno | 5 de 5 | 4.75 | 966 | **58.2 s** | 11.6 s | 57.8 s | 4,97x |
| Grand Master | energia | Decay | 5 de 5 | 4.63 | 989 | **43.3 s** | 8.7 s | 41.0 s | 4,74x |
| Grand Master | energia | Ice Storm | 5 de 5 | 4.73 | 810 | **52.9 s** | 10.6 s | 50.6 s | 4,78x |
| Grand Master | energia-agi | Flame | 1 de 5 | 1.97 | 99 | **314.8 s** | 63.0 s | 63.3 s | 1,00x |
| Grand Master | energia-agi | Twister | 5 de 5 | 9.76 | 497 | **62.4 s** | 12.5 s | 62.4 s | 5,00x |
| Grand Master | energia-agi | Evil Spirit | 5 de 5 | 9.81 | 499 | **62.2 s** | 12.4 s | 62.0 s | 4,98x |
| Grand Master | energia-agi | Hellfire | 3 de 5 | 2.97 | 696 | **97.8 s** | 19.6 s | 58.7 s | 3,00x |
| Grand Master | energia-agi | Aqua Beam | 5 de 5 | 4.89 | 880 | **62.8 s** | 12.6 s | 60.8 s | 4,85x |
| Grand Master | energia-agi | Cometfall | 1 de 5 | 0.98 | 205 | **151.6 s** | 30.3 s | 30.4 s | 1,00x |
| Grand Master | energia-agi | Inferno | 5 de 5 | 4.86 | 693 | **63.8 s** | 12.8 s | 63.1 s | 4,95x |
| Grand Master | energia-agi | Decay | 5 de 5 | 4.90 | 729 | **42.6 s** | 8.5 s | 42.3 s | 4,97x |
| Grand Master | energia-agi | Ice Storm | 5 de 5 | 4.88 | 580 | **53.5 s** | 10.7 s | 52.0 s | 4,85x |
| Grand Master | mixta | Flame | 1 de 5 | 1.96 | 97 | **330.6 s** | 66.1 s | 65.7 s | 0,99x |
| Grand Master | mixta | Twister | 5 de 5 | 9.79 | 498 | **64.6 s** | 12.9 s | 64.0 s | 4,95x |
| Grand Master | mixta | Evil Spirit | 5 de 5 | 9.61 | 491 | **65.5 s** | 13.1 s | 65.1 s | 4,96x |
| Grand Master | mixta | Hellfire | 3 de 5 | 2.88 | 679 | **100.1 s** | 20.0 s | 59.3 s | 2,96x |
| Grand Master | mixta | Aqua Beam | 5 de 5 | 4.85 | 875 | **63.2 s** | 12.6 s | 62.5 s | 4,95x |
| Grand Master | mixta | Cometfall | 1 de 5 | 0.98 | 204 | **157.9 s** | 31.6 s | 31.5 s | 1,00x |
| Grand Master | mixta | Inferno | 5 de 5 | 4.84 | 687 | **64.3 s** | 12.9 s | 64.0 s | 4,98x |
| Grand Master | mixta | Decay | 5 de 5 | 4.87 | 723 | **44.5 s** | 8.9 s | 43.2 s | 4,85x |
| Grand Master | mixta | Ice Storm | 5 de 5 | 4.89 | 583 | **55.2 s** | 11.0 s | 56.2 s | 5,10x |
| High Elf | arqueria | Triple Shot | 1 de 5 | 1.97 | 148 | **227.3 s** | 45.5 s | 22.5 s | 0,50x |
| High Elf | arqueria | Penetration | 5 de 5 | 4.96 | 838 | **40.2 s** | 8.0 s | 39.9 s | 4,96x |
| High Elf | arqueria | Multi-Shot | 1 de 5 | 5.90 | 688 | **40.6 s** | 8.1 s | 8.0 s | 0,99x |
| High Elf | arqueria-agi | Triple Shot | 1 de 5 | 1.99 | 167 | **184.8 s** | 37.0 s | 18.8 s | 0,51x |
| High Elf | arqueria-agi | Penetration | 5 de 5 | 4.95 | 911 | **33.8 s** | 6.8 s | 34.0 s | 5,03x |
| High Elf | arqueria-agi | Multi-Shot | 1 de 5 | 5.90 | 750 | **35.0 s** | 7.0 s | 6.9 s | 0,99x |
| Lord Emperor | fuerza | Earthshake | 5 de 5 | 4.84 | 33,856 | **3.7 s** | 0.7 s | 3.6 s | 4,91x |
| Lord Emperor | fuerza | Electric Spike | 5 de 5 | 4.74 | 27,412 | **2.6 s** | 0.5 s | 2.6 s | 4,91x |
| Lord Emperor | fuerza | Fire Scream | 5 de 5 | 4.84 | 26,066 | **1.9 s** | 0.4 s | 1.9 s | 4,93x |
| Lord Emperor | fuerza | Chaotic Diseier | 5 de 5 | 4.83 | 21,341 | **2.4 s** | 0.5 s | 2.4 s | 5,00x |
| Lord Emperor | comando | Earthshake | 5 de 5 | 4.84 | 32,114 | **3.9 s** | 0.8 s | 3.9 s | 4,99x |
| Lord Emperor | comando | Electric Spike | 5 de 5 | 4.80 | 25,959 | **2.8 s** | 0.6 s | 2.7 s | 4,92x |
| Lord Emperor | comando | Fire Scream | 5 de 5 | 4.79 | 20,658 | **2.4 s** | 0.5 s | 2.4 s | 4,93x |
| Lord Emperor | comando | Chaotic Diseier | 5 de 5 | 4.83 | 17,403 | **2.9 s** | 0.6 s | 2.9 s | 4,97x |
| Lord Emperor | fuerza-agi | Earthshake | 5 de 5 | 4.93 | 28,522 | **4.4 s** | 0.9 s | 4.3 s | 4,95x |
| Lord Emperor | fuerza-agi | Electric Spike | 5 de 5 | 4.89 | 24,782 | **2.2 s** | 0.4 s | 2.2 s | 4,87x |
| Lord Emperor | fuerza-agi | Fire Scream | 5 de 5 | 4.81 | 23,383 | **1.9 s** | 0.4 s | 1.8 s | 4,88x |
| Lord Emperor | fuerza-agi | Chaotic Diseier | 5 de 5 | 4.96 | 19,825 | **2.2 s** | 0.4 s | 2.2 s | 5,02x |

## Contra el contrato

`Factor` es por cuánto hay que multiplicar el daño de la skill para llegar al objetivo: es
directamente el cambio que hay que hacerle a su multiplicador, porque el daño escala lineal con él.

La fila de la build de referencia de cada clase es la que manda; las otras se miden y se
informan, porque no todas las builds de una clase matan a la misma velocidad.

| Clase | Build | Skill | Rol | Objetivo | Dist | Medido | Desvío | Factor |
|---|---|---|---|---|---|---|---|---|
| Blade Master | **fuerza** | combo -> Death Stab | un objetivo (referencia) | 30 s | 1 | 31.0 s ✅ | +3.3 % | ×1.033 |
| Blade Master | **fuerza** | combo -> Rageful Blow | un objetivo (referencia) | 30 s | 1 | 27.6 s ✅ | -8.1 % | ×0.919 |
| Blade Master | **fuerza** | combo -> Twisting Slash | un objetivo, reparte en el final | 30 s | 1 | 30.7 s ✅ | +2.3 % | ×1.023 |
| Blade Master | **fuerza** | Falling Slash | combustible del combo | 90 s | 1 | 96.5 s ✅ | +7.2 % | ×1.072 |
| Blade Master | **fuerza** | Lunge | combustible del combo | 90 s | 1 | 84.1 s ✅ | -6.6 % | ×0.934 |
| Blade Master | **fuerza** | Uppercut | combustible del combo | 90 s | 1 | 89.6 s ✅ | -0.5 % | ×0.995 |
| Blade Master | **fuerza** | Cyclone | combustible del combo | 90 s | 1 | 84.4 s ✅ | -6.3 % | ×0.937 |
| Blade Master | **fuerza** | Slash | combustible del combo | 90 s | 1 | 95.2 s ✅ | +5.8 % | ×1.058 |
| Blade Master | **fuerza** | Twisting Slash | spot (la única de área) | 50 s | 1 | 49.7 s ✅ | -0.6 % | ×0.994 |
| Blade Master | **fuerza** | Rageful Blow | un objetivo (wind strike) | 35 s | 3 | 36.2 s ✅ | +3.4 % | ×1.034 |
| Blade Master | **fuerza** | Death Stab | un objetivo, final de combo | 45 s | 1 | 44.8 s ✅ | -0.4 % | ×0.996 |
| Blade Master | **fuerza** | Crescent Moon Slash | un objetivo, secundaria | 60 s | 3 | 60.1 s ✅ | +0.2 % | ×1.002 |
| Blade Master | **fuerza** | Impale | un objetivo, secundaria | 60 s | 3 | 60.1 s ✅ | +0.2 % | ×1.002 |
| Blade Master | **fuerza** | Fire Breath | un objetivo, secundaria | 60 s | 3 | 60.1 s ✅ | +0.2 % | ×1.002 |
| Blade Master | **fuerza** | Strike of Destruction | un objetivo, a distancia | 60 s | 5 | 59.1 s ✅ | -1.4 % | ×0.986 |
| Blade Master | energia (informativa) | combo -> Death Stab | un objetivo (referencia) | 30 s | 1 | 23.5 s ⚠️ | -21.5 % | ×0.785 |
| Blade Master | energia (informativa) | combo -> Rageful Blow | un objetivo (referencia) | 30 s | 1 | 20.7 s ⚠️ | -31.1 % | ×0.689 |
| Blade Master | energia (informativa) | combo -> Twisting Slash | un objetivo, reparte en el final | 30 s | 1 | 22.9 s ⚠️ | -23.5 % | ×0.765 |
| Blade Master | energia (informativa) | Falling Slash | combustible del combo | 90 s | 1 | 60.1 s ⚠️ | -33.2 % | ×0.668 |
| Blade Master | energia (informativa) | Lunge | combustible del combo | 90 s | 1 | 52.5 s ⚠️ | -41.6 % | ×0.584 |
| Blade Master | energia (informativa) | Uppercut | combustible del combo | 90 s | 1 | 55.8 s ⚠️ | -38.0 % | ×0.620 |
| Blade Master | energia (informativa) | Cyclone | combustible del combo | 90 s | 1 | 52.6 s ⚠️ | -41.6 % | ×0.584 |
| Blade Master | energia (informativa) | Slash | combustible del combo | 90 s | 1 | 59.5 s ⚠️ | -33.9 % | ×0.661 |
| Blade Master | energia (informativa) | Twisting Slash | spot (la única de área) | 50 s | 1 | 30.3 s ⚠️ | -39.5 % | ×0.605 |
| Blade Master | energia (informativa) | Rageful Blow | un objetivo (wind strike) | 35 s | 3 | 22.5 s ⚠️ | -35.7 % | ×0.643 |
| Blade Master | energia (informativa) | Death Stab | un objetivo, final de combo | 45 s | 1 | 27.7 s ⚠️ | -38.4 % | ×0.616 |
| Blade Master | energia (informativa) | Crescent Moon Slash | un objetivo, secundaria | 60 s | 3 | 37.0 s ⚠️ | -38.3 % | ×0.617 |
| Blade Master | energia (informativa) | Impale | un objetivo, secundaria | 60 s | 3 | 37.4 s ⚠️ | -37.6 % | ×0.624 |
| Blade Master | energia (informativa) | Fire Breath | un objetivo, secundaria | 60 s | 3 | 37.3 s ⚠️ | -37.8 % | ×0.622 |
| Blade Master | energia (informativa) | Strike of Destruction | un objetivo, a distancia | 60 s | 5 | 37.7 s ⚠️ | -37.1 % | ×0.629 |
| Blade Master | fuerza-agi (informativa) | combo -> Death Stab | un objetivo (referencia) | 30 s | 1 | 29.0 s ✅ | -3.5 % | ×0.965 |
| Blade Master | fuerza-agi (informativa) | combo -> Rageful Blow | un objetivo (referencia) | 30 s | 1 | 29.0 s ✅ | -3.4 % | ×0.966 |
| Blade Master | fuerza-agi (informativa) | combo -> Twisting Slash | un objetivo, reparte en el final | 30 s | 1 | 29.5 s ✅ | -1.5 % | ×0.985 |
| Blade Master | fuerza-agi (informativa) | Falling Slash | combustible del combo | 90 s | 1 | 106.3 s ⚠️ | +18.1 % | ×1.181 |
| Blade Master | fuerza-agi (informativa) | Lunge | combustible del combo | 90 s | 1 | 92.9 s ✅ | +3.3 % | ×1.033 |
| Blade Master | fuerza-agi (informativa) | Uppercut | combustible del combo | 90 s | 1 | 97.6 s ✅ | +8.4 % | ×1.084 |
| Blade Master | fuerza-agi (informativa) | Cyclone | combustible del combo | 90 s | 1 | 92.8 s ✅ | +3.2 % | ×1.032 |
| Blade Master | fuerza-agi (informativa) | Slash | combustible del combo | 90 s | 1 | 102.8 s ⚠️ | +14.3 % | ×1.143 |
| Blade Master | fuerza-agi (informativa) | Twisting Slash | spot (la única de área) | 50 s | 1 | 53.2 s ✅ | +6.4 % | ×1.064 |
| Blade Master | fuerza-agi (informativa) | Rageful Blow | un objetivo (wind strike) | 35 s | 3 | 45.6 s ⚠️ | +30.4 % | ×1.304 |
| Blade Master | fuerza-agi (informativa) | Death Stab | un objetivo, final de combo | 45 s | 1 | 48.2 s ✅ | +7.1 % | ×1.071 |
| Blade Master | fuerza-agi (informativa) | Crescent Moon Slash | un objetivo, secundaria | 60 s | 3 | 65.1 s ✅ | +8.5 % | ×1.085 |
| Blade Master | fuerza-agi (informativa) | Impale | un objetivo, secundaria | 60 s | 3 | 66.0 s ✅ | +10.0 % | ×1.100 |
| Blade Master | fuerza-agi (informativa) | Fire Breath | un objetivo, secundaria | 60 s | 3 | 65.5 s ✅ | +9.2 % | ×1.092 |
| Blade Master | fuerza-agi (informativa) | Strike of Destruction | un objetivo, a distancia | 60 s | 5 | 74.2 s ⚠️ | +23.6 % | ×1.236 |
| Grand Master | **energia** | Cometfall | un objetivo (referencia) | 30 s | 1 | 30.0 s ✅ | 0.0 % | ×1.000 |
| Grand Master | **energia** | Decay | área chica y cercana | 45 s | 3 | 42.2 s ✅ | -6.1 % | ×0.939 |
| Grand Master | **energia** | Ice Storm | área ancha + control de hielo | 55 s | 3 | 53.3 s ✅ | -3.0 % | ×0.970 |
| Grand Master | **energia** | Evil Spirit | área de alcance largo | 60 s | 3 | 59.8 s ✅ | -0.4 % | ×0.996 |
| Grand Master | **energia** | Poison | un objetivo, secundaria | 60 s | 3 | 59.9 s ✅ | -0.2 % | ×0.998 |
| Grand Master | **energia** | Meteorite | un objetivo, secundaria | 60 s | 3 | 59.7 s ✅ | -0.5 % | ×0.995 |
| Grand Master | **energia** | Lightning | un objetivo, secundaria | 60 s | 3 | 60.1 s ✅ | +0.2 % | ×1.002 |
| Grand Master | **energia** | Fire Ball | un objetivo, secundaria | 60 s | 3 | 59.6 s ✅ | -0.6 % | ×0.994 |
| Grand Master | **energia** | Flame | área, secundaria | 60 s | 3 | 60.5 s ✅ | +0.9 % | ×1.009 |
| Grand Master | **energia** | Ice | un objetivo, secundaria | 60 s | 3 | 60.0 s ✅ | -0.1 % | ×0.999 |
| Grand Master | **energia** | Twister | área, secundaria | 60 s | 3 | 62.7 s ✅ | +4.4 % | ×1.044 |
| Grand Master | **energia** | Hellfire | área, secundaria | 60 s | 1 | 57.7 s ✅ | -3.9 % | ×0.961 |
| Grand Master | **energia** | Power Wave | un objetivo, secundaria | 60 s | 3 | 60.0 s ✅ | 0.0 % | ×1.000 |
| Grand Master | **energia** | Aqua Beam | área, secundaria | 60 s | 3 | 61.6 s ✅ | +2.7 % | ×1.027 |
| Grand Master | **energia** | Inferno | área, secundaria | 60 s | 1 | 57.8 s ✅ | -3.7 % | ×0.963 |
| Grand Master | **energia** | Energy Ball | un objetivo, secundaria | 60 s | 3 | 59.9 s ✅ | -0.2 % | ×0.998 |
| Grand Master | **energia** | Nova | un objetivo, secundaria | 60 s | 3 | 59.9 s ✅ | -0.1 % | ×0.999 |
| Grand Master | **energia** | Lance | un objetivo, secundaria | 60 s | 3 | 60.1 s ✅ | +0.1 % | ×1.001 |
| Grand Master | energia-agi (informativa) | Cometfall | un objetivo (referencia) | 30 s | 1 | 30.6 s ✅ | +1.9 % | ×1.019 |
| Grand Master | energia-agi (informativa) | Decay | área chica y cercana | 45 s | 3 | 42.3 s ✅ | -6.0 % | ×0.940 |
| Grand Master | energia-agi (informativa) | Ice Storm | área ancha + control de hielo | 55 s | 3 | 53.8 s ✅ | -2.2 % | ×0.978 |
| Grand Master | energia-agi (informativa) | Evil Spirit | área de alcance largo | 60 s | 3 | 63.4 s ✅ | +5.7 % | ×1.057 |
| Grand Master | energia-agi (informativa) | Poison | un objetivo, secundaria | 60 s | 3 | 61.9 s ✅ | +3.2 % | ×1.032 |
| Grand Master | energia-agi (informativa) | Meteorite | un objetivo, secundaria | 60 s | 3 | 61.5 s ✅ | +2.5 % | ×1.025 |
| Grand Master | energia-agi (informativa) | Lightning | un objetivo, secundaria | 60 s | 3 | 62.0 s ✅ | +3.3 % | ×1.033 |
| Grand Master | energia-agi (informativa) | Fire Ball | un objetivo, secundaria | 60 s | 3 | 62.0 s ✅ | +3.3 % | ×1.033 |
| Grand Master | energia-agi (informativa) | Flame | área, secundaria | 60 s | 3 | 63.3 s ✅ | +5.4 % | ×1.054 |
| Grand Master | energia-agi (informativa) | Ice | un objetivo, secundaria | 60 s | 3 | 61.9 s ✅ | +3.1 % | ×1.031 |
| Grand Master | energia-agi (informativa) | Twister | área, secundaria | 60 s | 3 | 63.4 s ✅ | +5.7 % | ×1.057 |
| Grand Master | energia-agi (informativa) | Hellfire | área, secundaria | 60 s | 1 | 58.7 s ✅ | -2.2 % | ×0.978 |
| Grand Master | energia-agi (informativa) | Power Wave | un objetivo, secundaria | 60 s | 3 | 61.7 s ✅ | +2.9 % | ×1.029 |
| Grand Master | energia-agi (informativa) | Aqua Beam | área, secundaria | 60 s | 3 | 60.8 s ✅ | +1.4 % | ×1.014 |
| Grand Master | energia-agi (informativa) | Inferno | área, secundaria | 60 s | 1 | 64.9 s ✅ | +8.2 % | ×1.082 |
| Grand Master | energia-agi (informativa) | Energy Ball | un objetivo, secundaria | 60 s | 3 | 62.2 s ✅ | +3.6 % | ×1.036 |
| Grand Master | energia-agi (informativa) | Nova | un objetivo, secundaria | 60 s | 3 | 60.5 s ✅ | +0.8 % | ×1.008 |
| Grand Master | energia-agi (informativa) | Lance | un objetivo, secundaria | 60 s | 3 | 60.3 s ✅ | +0.5 % | ×1.005 |
| Grand Master | mixta (informativa) | Cometfall | un objetivo (referencia) | 30 s | 1 | 32.1 s ✅ | +6.9 % | ×1.069 |
| Grand Master | mixta (informativa) | Decay | área chica y cercana | 45 s | 3 | 43.2 s ✅ | -4.1 % | ×0.959 |
| Grand Master | mixta (informativa) | Ice Storm | área ancha + control de hielo | 55 s | 3 | 56.3 s ✅ | +2.4 % | ×1.024 |
| Grand Master | mixta (informativa) | Evil Spirit | área de alcance largo | 60 s | 3 | 65.1 s ✅ | +8.5 % | ×1.085 |
| Grand Master | mixta (informativa) | Poison | un objetivo, secundaria | 60 s | 3 | 64.7 s ✅ | +7.8 % | ×1.078 |
| Grand Master | mixta (informativa) | Meteorite | un objetivo, secundaria | 60 s | 3 | 64.4 s ✅ | +7.4 % | ×1.074 |
| Grand Master | mixta (informativa) | Lightning | un objetivo, secundaria | 60 s | 3 | 64.7 s ✅ | +7.8 % | ×1.078 |
| Grand Master | mixta (informativa) | Fire Ball | un objetivo, secundaria | 60 s | 3 | 64.9 s ✅ | +8.1 % | ×1.081 |
| Grand Master | mixta (informativa) | Flame | área, secundaria | 60 s | 3 | 65.9 s ✅ | +9.8 % | ×1.098 |
| Grand Master | mixta (informativa) | Ice | un objetivo, secundaria | 60 s | 3 | 64.7 s ✅ | +7.8 % | ×1.078 |
| Grand Master | mixta (informativa) | Twister | área, secundaria | 60 s | 3 | 64.0 s ✅ | +6.6 % | ×1.066 |
| Grand Master | mixta (informativa) | Hellfire | área, secundaria | 60 s | 1 | 59.3 s ✅ | -1.1 % | ×0.989 |
| Grand Master | mixta (informativa) | Power Wave | un objetivo, secundaria | 60 s | 3 | 64.5 s ✅ | +7.4 % | ×1.074 |
| Grand Master | mixta (informativa) | Aqua Beam | área, secundaria | 60 s | 3 | 63.3 s ✅ | +5.5 % | ×1.055 |
| Grand Master | mixta (informativa) | Inferno | área, secundaria | 60 s | 1 | 65.5 s ✅ | +9.2 % | ×1.092 |
| Grand Master | mixta (informativa) | Energy Ball | un objetivo, secundaria | 60 s | 3 | 64.7 s ✅ | +7.9 % | ×1.079 |
| Grand Master | mixta (informativa) | Nova | un objetivo, secundaria | 60 s | 3 | 63.0 s ✅ | +5.0 % | ×1.050 |
| Grand Master | mixta (informativa) | Lance | un objetivo, secundaria | 60 s | 3 | 62.9 s ✅ | +4.9 % | ×1.049 |
| High Elf | **arqueria** | Triple Shot | un objetivo (referencia) | 30 s | 1 | 22.5 s ⚠️ | -24.9 % | ×0.751 |
| High Elf | **arqueria** | Ice Arrow | un objetivo + control | 40 s | 3 | 40.0 s ✅ | -0.1 % | ×0.999 |
| High Elf | **arqueria** | Penetration | un objetivo, a distancia | 40 s | 3 | 39.9 s ✅ | -0.2 % | ×0.998 |
| High Elf | **arqueria** | Multi-Shot | spot (la única de área) | 50 s | 3 | 24.7 s ⚠️ | -50.6 % | ×0.494 |
| High Elf | arqueria-agi (informativa) | Triple Shot | un objetivo (referencia) | 30 s | 1 | 18.8 s ⚠️ | -37.3 % | ×0.627 |
| High Elf | arqueria-agi (informativa) | Ice Arrow | un objetivo + control | 40 s | 3 | 36.8 s ✅ | -8.1 % | ×0.919 |
| High Elf | arqueria-agi (informativa) | Penetration | un objetivo, a distancia | 40 s | 3 | 34.4 s ⚠️ | -13.9 % | ×0.861 |
| High Elf | arqueria-agi (informativa) | Multi-Shot | spot (la única de área) | 50 s | 3 | 20.6 s ⚠️ | -58.7 % | ×0.413 |
| Lord Emperor | **fuerza** | Fire Scream | un objetivo (principal) | 50 s | 3 | 1.9 s ⚠️ | -96.2 % | ×0.038 |
| Lord Emperor | **fuerza** | Force Wave | un objetivo, la del cetro | 60 s | 3 | 2.1 s ⚠️ | -96.6 % | ×0.034 |
| Lord Emperor | **fuerza** | Fire Burst | spot (la única de área) | 60 s | 3 | 2.0 s ⚠️ | -96.7 % | ×0.033 |
| Lord Emperor | **fuerza** | Chaotic Diseier | un objetivo, secundaria | 70 s | 3 | 2.4 s ⚠️ | -96.6 % | ×0.034 |
| Lord Emperor | **fuerza** | Electric Spike | un objetivo, a distancia | 80 s | 5 | 2.6 s ⚠️ | -96.8 % | ×0.032 |
| Lord Emperor | **fuerza** | Earthshake | área, sólo montado | 80 s | 5 | 3.6 s ⚠️ | -95.5 % | ×0.045 |
| Lord Emperor | **fuerza** | Force | inicial | 100 s | 3 | 2.1 s ⚠️ | -97.9 % | ×0.021 |
| Lord Emperor | comando (informativa) | Fire Scream | un objetivo (principal) | 50 s | 3 | 2.4 s ⚠️ | -95.2 % | ×0.048 |
| Lord Emperor | comando (informativa) | Force Wave | un objetivo, la del cetro | 60 s | 3 | 2.6 s ⚠️ | -95.7 % | ×0.043 |
| Lord Emperor | comando (informativa) | Fire Burst | spot (la única de área) | 60 s | 3 | 2.5 s ⚠️ | -95.9 % | ×0.041 |
| Lord Emperor | comando (informativa) | Chaotic Diseier | un objetivo, secundaria | 70 s | 3 | 3.1 s ⚠️ | -95.5 % | ×0.045 |
| Lord Emperor | comando (informativa) | Electric Spike | un objetivo, a distancia | 80 s | 5 | 2.7 s ⚠️ | -96.6 % | ×0.034 |
| Lord Emperor | comando (informativa) | Earthshake | área, sólo montado | 80 s | 5 | 3.9 s ⚠️ | -95.2 % | ×0.048 |
| Lord Emperor | comando (informativa) | Force | inicial | 100 s | 3 | 2.7 s ⚠️ | -97.3 % | ×0.027 |
| Lord Emperor | fuerza-agi (informativa) | Fire Scream | un objetivo (principal) | 50 s | 3 | 1.9 s ⚠️ | -96.3 % | ×0.037 |
| Lord Emperor | fuerza-agi (informativa) | Force Wave | un objetivo, la del cetro | 60 s | 3 | 2.0 s ⚠️ | -96.7 % | ×0.033 |
| Lord Emperor | fuerza-agi (informativa) | Fire Burst | spot (la única de área) | 60 s | 3 | 1.9 s ⚠️ | -96.8 % | ×0.032 |
| Lord Emperor | fuerza-agi (informativa) | Chaotic Diseier | un objetivo, secundaria | 70 s | 3 | 2.2 s ⚠️ | -96.8 % | ×0.032 |
| Lord Emperor | fuerza-agi (informativa) | Electric Spike | un objetivo, a distancia | 80 s | 5 | 2.2 s ⚠️ | -97.2 % | ×0.028 |
| Lord Emperor | fuerza-agi (informativa) | Earthshake | área, sólo montado | 80 s | 5 | 4.4 s ⚠️ | -94.5 % | ×0.055 |
| Lord Emperor | fuerza-agi (informativa) | Force | inicial | 100 s | 3 | 2.0 s ⚠️ | -98.0 % | ×0.020 |
